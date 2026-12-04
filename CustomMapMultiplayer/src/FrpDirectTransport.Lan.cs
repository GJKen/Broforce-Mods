using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace CustomMapMultiplayer
{
    internal sealed partial class FrpDirectTransport
    {
        private const int LanDiscoveryPort = 27046;
        private const string LanDiscoveryMagic = "CMM.LAN.1";
        private UdpClient _lanDiscovery;
        private string _lanQueryId;

        internal event Action<IPEndPoint, string> LanRoomQueryReceived;
        internal event Action<string, IPEndPoint, string> LanRoomDiscovered;

        internal void DiscoverLanRooms()
        {
            if (_lanDiscovery == null || IsHost)
            {
                return;
            }
            _lanQueryId = Guid.NewGuid().ToString("N");
            var broadcasts = new HashSet<IPAddress>();
            broadcasts.Add(IPAddress.Broadcast);
            foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus != OperationalStatus.Up ||
                    adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                {
                    continue;
                }
                foreach (var address in adapter.GetIPProperties().UnicastAddresses)
                {
                    if (address.Address.AddressFamily != AddressFamily.InterNetwork ||
                        address.IPv4Mask == null)
                    {
                        continue;
                    }
                    var bytes = address.Address.GetAddressBytes();
                    var mask = address.IPv4Mask.GetAddressBytes();
                    for (var i = 0; i < bytes.Length; i++)
                    {
                        bytes[i] = (byte)(bytes[i] | ~mask[i]);
                    }
                    broadcasts.Add(new IPAddress(bytes));
                }
            }
            foreach (var address in broadcasts)
            {
                SendLanPacket(new IPEndPoint(address, LanDiscoveryPort), 0, _lanQueryId, null);
            }
        }

        // Changes only this connection; the user's manually configured FRP endpoint is retained.
        internal bool SelectRoomEndpoint(IPEndPoint endpoint)
        {
            if (!IsClientRunning)
            {
                return false;
            }
            if (endpoint == null || (endpoint.Equals(_remoteEndpoint) && !_fatalConnectionError &&
                !IsConnectionRetryPaused))
            {
                RequestClientConnection();
                return true;
            }
            var configuration = _activeConfiguration.WithEndpoint(endpoint);
            Stop("selected LAN room");
            _clientConnectionRequested = true;
            _pendingConfiguration = configuration;
            ContinuePendingStart();
            return true;
        }

        internal void ReplyLanRoom(IPEndPoint endpoint, string queryId, string encodedRoom)
        {
            SendLanPacket(endpoint, 1, queryId, encodedRoom);
        }

        private void StartLanDiscovery()
        {
            try
            {
                _lanDiscovery = new UdpClient(IsHost ? LanDiscoveryPort : 0);
                _lanDiscovery.EnableBroadcast = true;
            }
            catch (SocketException exception)
            {
                StopLanDiscovery();
                DiagnosticLog.Warning("FRP_LAN discovery unavailable; error=" + exception.SocketErrorCode + ".");
            }
        }

        private void StopLanDiscovery()
        {
            if (_lanDiscovery != null)
            {
                _lanDiscovery.Close();
                _lanDiscovery = null;
            }
            _lanQueryId = null;
        }

        private void SendLanPacket(IPEndPoint endpoint, byte kind, string queryId, string encodedRoom)
        {
            if (_lanDiscovery == null)
            {
                return;
            }
            using (var buffer = new MemoryStream())
            using (var writer = new BinaryWriter(buffer, Encoding.UTF8))
            {
                writer.Write(LanDiscoveryMagic);
                writer.Write(kind);
                writer.Write(queryId);
                if (kind == 1)
                {
                    writer.Write(ProtocolVersion);
                    writer.Write(BuildMetadata.BuildHash);
                    writer.Write(_localMachineId);
                    writer.Write(_peer.Port);
                    writer.Write(encodedRoom);
                }
                var bytes = buffer.ToArray();
                if (bytes.Length > MaxRoomStateBytes + 1024)
                {
                    return;
                }
                try
                {
                    _lanDiscovery.Send(bytes, bytes.Length, endpoint);
                }
                catch (SocketException exception)
                {
                    DiagnosticLog.Warning("FRP_LAN discovery send failed; error=" + exception.SocketErrorCode + ".");
                }
            }
        }

        private void UpdateLanDiscovery()
        {
            if (_lanDiscovery == null)
            {
                return;
            }
            try
            {
                for (var count = 0; count < 32 && _lanDiscovery.Available > 0; count++)
                {
                    var sender = new IPEndPoint(IPAddress.Any, 0);
                    var bytes = _lanDiscovery.Receive(ref sender);
                    if (bytes.Length > MaxRoomStateBytes + 1024)
                    {
                        continue;
                    }
                    try
                    {
                        ReadLanPacket(bytes, sender);
                    }
                    catch (IOException) { } // Ignore incomplete or malformed discovery datagrams.
                    catch (FormatException) { }
                }
            }
            catch (SocketException exception)
            {
                StopLanDiscovery();
                DiagnosticLog.Warning("FRP_LAN discovery stopped; error=" + exception.SocketErrorCode + ".");
            }
        }

        private void ReadLanPacket(byte[] bytes, IPEndPoint sender)
        {
            using (var reader = new BinaryReader(new MemoryStream(bytes), Encoding.UTF8))
            {
                if (reader.ReadString() != LanDiscoveryMagic)
                {
                    return;
                }
                var kind = reader.ReadByte();
                var queryId = reader.ReadString();
                if (kind == 0 && IsHost && queryId.Length == 32)
                {
                    Raise(LanRoomQueryReceived, sender, queryId, "LAN room query");
                }
                else if (kind == 1 && !IsHost && _lanQueryId != null && queryId == _lanQueryId)
                {
                    if (reader.ReadInt32() != ProtocolVersion ||
                        !BuildHashesMatch(reader.ReadString(), BuildMetadata.BuildHash))
                    {
                        return;
                    }
                    var machineId = reader.ReadString();
                    var port = reader.ReadInt32();
                    var room = reader.ReadString();
                    if (port < 1 || port > 65535 || machineId.Length != 32 ||
                        machineId == _localMachineId || Encoding.UTF8.GetByteCount(room) > MaxRoomStateBytes)
                    {
                        return;
                    }
                    Raise(LanRoomDiscovered, machineId, new IPEndPoint(sender.Address, port), room, "LAN room discovery");
                }
            }
        }
    }
}
