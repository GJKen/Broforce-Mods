using UnityEngine;
using Networking;

namespace TestMod
{
    internal sealed class TestModBehaviour : MonoBehaviour
    {
        private const float AutoKillRetryInterval = 0.1f;

        private readonly CameraCompatibility _cameraCompatibility = new CameraCompatibility();
        private string _sceneName;
        private bool _autoKillDone;
        private float _nextAutoKillAt;
        private bool _bossRushAutoJoinPending;
        private int _bossRushControllerId;
        private float _bossRushAutoJoinDeadline;

        private const float BossRushAutoJoinTimeout = 15f;

        internal int LastKillCount { get; private set; }

        internal static TestModBehaviour Create()
        {
            var gameObject = new GameObject("TestMod");
            DontDestroyOnLoad(gameObject);
            return gameObject.AddComponent<TestModBehaviour>();
        }

        internal void Stop()
        {
            _cameraCompatibility.Release();
            if (gameObject != null)
            {
                Destroy(gameObject);
            }
        }

        internal void OnAutoKillSettingChanged()
        {
            _autoKillDone = false;
            _nextAutoKillAt = 0f;
        }

        internal void QueueBossRushAutoJoin(int controllerId)
        {
            _bossRushControllerId = controllerId;
            _bossRushAutoJoinPending = true;
            _bossRushAutoJoinDeadline = Time.realtimeSinceStartup + BossRushAutoJoinTimeout;
        }

        private void Update()
        {
            Plugin.UpdatePlayerCheats();
            UpdateCameraCompatibility();
            var sceneName = Application.loadedLevelName;
            if (sceneName != _sceneName)
            {
                _sceneName = sceneName;
                BossRushLauncher.OnSceneChanged(sceneName);
                _autoKillDone = false;
                _nextAutoKillAt = 0f;
                LastKillCount = 0;
            }

            UpdateBossRushAutoJoin();

            if (!Plugin.AutoKillEnabled || Map.MapData == null || _autoKillDone ||
                Time.realtimeSinceStartup < _nextAutoKillAt)
            {
                return;
            }

            var mooks = FindObjectsOfType<Mook>();
            if (mooks.Length == 0)
            {
                _nextAutoKillAt = Time.realtimeSinceStartup + AutoKillRetryInterval;
                return;
            }

            var killedCount = KillVisibleEnemies(mooks);
            _nextAutoKillAt = Time.realtimeSinceStartup + AutoKillRetryInterval;
            if (killedCount > 0)
            {
                _autoKillDone = true;
                Plugin.Log("Automatic cleanup killed " + killedCount +
                    " Mooks in scene " + sceneName + ".");
            }
        }

        private void UpdateBossRushAutoJoin()
        {
            if (!_bossRushAutoJoinPending) return;

            if (Time.realtimeSinceStartup >= _bossRushAutoJoinDeadline)
            {
                _bossRushAutoJoinPending = false;
                Plugin.Log("Boss Rush auto-join timed out before the join screen became ready.");
                return;
            }

            if (Application.loadedLevelName != LevelSelectionController.JoinScene ||
                SingletonNetObj<JoinScreen>.Instance == null)
            {
                return;
            }

            _bossRushAutoJoinPending = false;
            if (HeroController.GetPlayersPlayingCount() > 0)
            {
                Plugin.Log("Boss Rush auto-join skipped because a player already joined.");
                return;
            }

            JoinScreen.RequestJoin(_bossRushControllerId, PID.MyID, PlayerOptions.Instance.PlayerName);
            Plugin.Log("Boss Rush auto-joined one player with controller " + _bossRushControllerId + ".");
        }

        internal int KillVisibleEnemies()
        {
            return KillVisibleEnemies(FindObjectsOfType<Mook>());
        }

        internal void UpdateCameraCompatibility()
        {
            _cameraCompatibility.Update();
        }

        private int KillVisibleEnemies(Mook[] mooks)
        {
            var killedCount = 0;

            for (var index = 0; index < mooks.Length; index++)
            {
                var mook = mooks[index];
                if (mook == null || mook.destroyed || mook.IsHero || !mook.IsMine || mook.health <= 0)
                {
                    continue;
                }

                if (!SortOfFollow.IsItSortOfVisible(mook.X, mook.Y, 0f, 0f))
                {
                    continue;
                }

                mook.Death();
                killedCount++;
            }

            LastKillCount = killedCount;
            Plugin.Log("Killed " + killedCount + " visible owned Mooks.");
            return killedCount;
        }
    }
}
