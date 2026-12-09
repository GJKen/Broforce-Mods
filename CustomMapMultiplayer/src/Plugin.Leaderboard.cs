using System;
using System.Globalization;
using System.Runtime.InteropServices;
using RocketLib.Menus.Core;
using Steamworks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CustomMapMultiplayer
{
    public static partial class Plugin
    {
        internal const string PauseMenuLeaderboardActionDisplayText = "Map leaderboard";
        private static bool _leaderboardActionRegistered;
        private static WorkshopLeaderboard _leaderboard;
        private static Menu _leaderboardParent;
        private static Scene _leaderboardScene;
        private static int _leaderboardOpenedFrame, _leaderboardClosedFrame = -1, _leaderboardGuiInputFrame = -1;
        private static ulong _leaderboardCurrentMapId;
        private static string _leaderboardCurrentTitle, _leaderboardTitle;
        private static string _leaderboardMapInput = "", _leaderboardPageInput = "1";
        private static int _leaderboardObservedPage = 1;
        private static bool _leaderboardInputError, _leaderboardCursorVisible;
        private static bool _leaderboardFromSettings, _leaderboardPickingMap;
        private static bool _leaderboardLocatePending;
        private static CursorLockMode _leaderboardCursorLock;
        private static Vector2 _leaderboardScroll;
        private static GUIStyle _leaderboardRowStyle, _leaderboardTimeStyle, _leaderboardEmptyStyle, _leaderboardPageStyle;
        private static GUIStyle _leaderboardNameStyle;
        private static GUIStyle _leaderboardHeadingStyle, _leaderboardSummaryStyle, _leaderboardCountStyle;
        private static GUIStyle _leaderboardPageInputStyle;
        private static int _leaderboardCursorFrame = -1;
        private static bool _leaderboardOverlayActive;
        private static Callback<GameOverlayActivated_t> _leaderboardOverlayCallback;

        private static void RegisterPauseMenuLeaderboardAction()
        {
            if (_leaderboardActionRegistered) return;
            MenuRegistry.RegisterAction(PauseMenuLeaderboardActionDisplayText, OpenLeaderboard,
                TargetMenu.PauseMenu, PositionMode.After, "OPTIONS", 1,
                menu => _behaviour != null && HarmonyDiagnostics.CanShowLeaderboardMenuItem());
            _leaderboardActionRegistered = true;
        }

        private static SettingsUiText LeaderboardText
        {
            get { return SettingsUiLocalization.Get(Settings.SettingsLanguage); }
        }

        private static void OpenLeaderboard(Menu parent)
        {
            if (!HarmonyDiagnostics.CanShowLeaderboardMenuItem()) return;
            OpenLeaderboard(parent, HarmonyDiagnostics.GetCurrentLeaderboardWorkshopId());
        }

        private static void OpenSelectedMapLeaderboard()
        {
            ulong id;
            if (WorkshopLeaderboard.TryParseWorkshopId(Settings.WorkshopId ?? "", out id))
                OpenLeaderboard(null, id);
        }

        private static void OpenLeaderboard(Menu parent, ulong id)
        {
            if (_behaviour == null || _leaderboard != null) return;
            _leaderboardParent = parent;
            _leaderboardFromSettings = parent == null;
            _leaderboardPickingMap = false;
            _leaderboardScene = SceneManager.GetActiveScene();
            _leaderboardOpenedFrame = Time.frameCount;
            _leaderboardCurrentMapId = HarmonyDiagnostics.CanShowLeaderboardMenuItem()
                ? HarmonyDiagnostics.GetCurrentLeaderboardWorkshopId() : 0;
            var campaign = LevelSelectionController.currentCampaign;
            _leaderboardCurrentTitle = campaign == null ? "" : campaign.header.name;
            _leaderboardCursorVisible = Cursor.visible;
            _leaderboardCursorLock = Cursor.lockState;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _leaderboard = new WorkshopLeaderboard();
            _leaderboardOverlayActive = false;
            if (Application.platform == RuntimePlatform.WindowsPlayer && IntPtr.Size == 8 && SteamAPI.IsSteamRunning())
                _leaderboardOverlayCallback = Callback<GameOverlayActivated_t>.Create(OnLeaderboardOverlayActivated);
            // Hide only the native menu; keep its existing local/network pause state intact.
            if (parent != null) parent.MenuActive = false;
            LoadLeaderboardMap(id);
        }

        private static void LoadLeaderboardMap(ulong id)
        {
            _leaderboardLocatePending = false;
            _leaderboardInputError = false;
            _leaderboardMapInput = id == 0 ? "" : id.ToString(CultureInfo.InvariantCulture);
            _leaderboardPageInput = "1";
            _leaderboardObservedPage = 1;
            _leaderboardScroll = Vector2.zero;
            _leaderboardTitle = id == _leaderboardCurrentMapId ? _leaderboardCurrentTitle : "";
            if (string.IsNullOrEmpty(_leaderboardTitle))
            {
                foreach (var item in WorkshopMapDirectory.Items)
                    if (item.WorkshopId == id) { _leaderboardTitle = item.Title; break; }
            }
            if (string.IsNullOrEmpty(_leaderboardTitle))
                _leaderboardTitle = id == 0 ? LeaderboardText.LeaderboardLocalMap : "Workshop #" + id;
            _leaderboard.Load(id);
        }

        internal static void CloseLeaderboard(bool restoreMenu)
        {
            if (_leaderboard == null) return;
            SetLeaderboardSystemCursor(false);
            if (_leaderboardOverlayCallback != null)
            {
                _leaderboardOverlayCallback.Unregister();
                _leaderboardOverlayCallback = null;
            }
            _leaderboard.Close();
            _leaderboard = null;
            _leaderboardClosedFrame = Time.frameCount;
            if (SceneManager.GetActiveScene().Equals(_leaderboardScene))
            {
                Cursor.visible = _leaderboardCursorVisible;
                Cursor.lockState = _leaderboardCursorLock;
                if (restoreMenu && _leaderboardParent != null && PauseController.pauseStatus == PauseStatus.MenuPause)
                    _leaderboardParent.MenuActive = true;
            }
            _leaderboardParent = null;
            _leaderboardPickingMap = false;
            _leaderboardRowStyle = _leaderboardTimeStyle = _leaderboardEmptyStyle = _leaderboardPageStyle = null;
            _leaderboardNameStyle = null;
            _leaderboardHeadingStyle = _leaderboardSummaryStyle = _leaderboardCountStyle = null;
            _leaderboardPageInputStyle = null;
        }

        internal static void UpdateLeaderboard()
        {
            if (_leaderboard == null) return;
            if (!Application.isFocused || _leaderboardCursorFrame < Time.frameCount - 1)
                SetLeaderboardSystemCursor(false);
            if (!SceneManager.GetActiveScene().Equals(_leaderboardScene) ||
                (_leaderboardFromSettings
                    ? !UnityModManagerNet.UnityModManager.UI.Instance.Opened
                    : PauseController.pauseStatus != PauseStatus.MenuPause || !HarmonyDiagnostics.CanShowLeaderboardMenuItem()))
            {
                CloseLeaderboard(false);
                return;
            }
            _leaderboard.Update();
        }

        internal static bool HandleLeaderboardPauseInput()
        {
            if (_leaderboard == null) return Time.frameCount != _leaderboardClosedFrame;
            if (_leaderboardFromSettings) return false;
            var cancel = InputReader.GetControllerPressingCancel();
            var start = InputReader.GetControllerPressingStart(false, false);
            var owner = PauseController.pausedByController;
            if (Time.frameCount > _leaderboardOpenedFrame && Time.frameCount != _leaderboardGuiInputFrame &&
                (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Pause) ||
                 (cancel >= 0 && (owner < 0 || cancel == owner)) ||
                 (start >= 0 && (owner < 0 || start == owner))))
            {
                if (_leaderboardPickingMap) _leaderboardPickingMap = false;
                else CloseLeaderboard(true);
                _leaderboardGuiInputFrame = Time.frameCount;
            }
            // Consume the close frame too, so one Esc never also resumes the game.
            return false;
        }

        private static void QueryLeaderboardInput()
        {
            ulong id;
            if (WorkshopLeaderboard.TryParseWorkshopId(_leaderboardMapInput, out id)) LoadLeaderboardMap(id);
            else _leaderboardInputError = true;
            GUI.FocusControl(null);
        }

        private static void ChangeLeaderboardPage(int page)
        {
            _leaderboardLocatePending = false;
            _leaderboard.RequestPage(page);
            _leaderboardPageInput = _leaderboard.Page.ToString(CultureInfo.InvariantCulture);
            _leaderboardScroll = Vector2.zero;
        }

        private static void JumpLeaderboardPage()
        {
            int page;
            if (Int32.TryParse(_leaderboardPageInput, out page)) ChangeLeaderboardPage(page);
            else _leaderboardPageInput = _leaderboard.Page.ToString(CultureInfo.InvariantCulture);
            GUI.FocusControl(null);
        }

        internal static void DrawLeaderboard()
        {
            if (_leaderboard == null || _leaderboardFromSettings) return;
            var previousMatrix = GUI.matrix;
            var previousColor = GUI.color;
            var previousDepth = GUI.depth;
            var previousEnabled = GUI.enabled;
            try
            {
                GUI.depth = -100;
                GUI.enabled = true;
                GUI.color = new Color(0f, 0f, 0f, 0.78f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                var scale = Mathf.Min(1f, Mathf.Min((Screen.width - 32f) / 920f, (Screen.height - 32f) / 650f));
                GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
                var window = new Rect((Screen.width / scale - 920f) / 2f, (Screen.height / scale - 650f) / 2f, 920f, 650f);
                GUILayout.BeginArea(window, GetSettingsContentPanelStyle());
                DrawLeaderboardContent(920f);
                GUILayout.EndArea();
            }
            finally
            {
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                GUI.depth = previousDepth;
                GUI.enabled = previousEnabled;
            }
        }

        private static void DrawLeaderboardSettings()
        {
            ConfigureSettingsLayout();
            var width = SettingsNavigationWidth + 8f + SettingsContentWidth;
            GUILayout.BeginVertical(GetSettingsContentPanelStyle(), GUILayout.Width(width), GUILayout.Height(650f));
            DrawLeaderboardContent(width);
            GUILayout.EndVertical();
        }

        private static void DrawLeaderboardContent(float width)
        {
            var text = LeaderboardText;
            if (_leaderboardPickingMap)
            {
                SetLeaderboardSystemCursor(false);
                DrawWorkshopMapSelectionPage(text, true, width);
                return;
            }
            if (_leaderboardObservedPage != _leaderboard.Page)
            {
                _leaderboardObservedPage = _leaderboard.Page;
                _leaderboardPageInput = _leaderboard.Page.ToString(CultureInfo.InvariantCulture);
                _leaderboardScroll = Vector2.zero;
            }
            if (_leaderboardLocatePending && _leaderboard.Status != LeaderboardStatus.Loading)
            {
                var ownIndex = _leaderboard.Rows.FindIndex(row => row.m_steamIDUser == _leaderboard.LocalUser);
                if (ownIndex >= 0) _leaderboardScroll.y = Mathf.Max(0, (ownIndex - 2) * 34);
                _leaderboardLocatePending = false;
            }
            var busy = _leaderboard.Status == LeaderboardStatus.Loading;
            var canPage = _leaderboard.HasLeaderboard && !busy;
            var evt = Event.current;
            if (evt.type == EventType.KeyDown && Time.frameCount != _leaderboardGuiInputFrame)
            {
                if (evt.keyCode == KeyCode.Escape)
                {
                    CloseLeaderboard(true);
                    evt.Use();
                    return;
                }
                var focus = GUI.GetNameOfFocusedControl();
                if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
                {
                    if (focus == "CMM_LeaderboardMap") { QueryLeaderboardInput(); evt.Use(); }
                    else if (focus == "CMM_LeaderboardPage" && canPage) { JumpLeaderboardPage(); evt.Use(); }
                }
                else if (canPage && focus != "CMM_LeaderboardMap" && focus != "CMM_LeaderboardPage")
                {
                    if (evt.keyCode == KeyCode.RightArrow || evt.keyCode == KeyCode.PageDown) { ChangeLeaderboardPage(_leaderboard.Page + 1); evt.Use(); }
                    else if (evt.keyCode == KeyCode.LeftArrow || evt.keyCode == KeyCode.PageUp) { ChangeLeaderboardPage(_leaderboard.Page - 1); evt.Use(); }
                    else if (evt.keyCode == KeyCode.UpArrow || evt.keyCode == KeyCode.Home) { ChangeLeaderboardPage(1); evt.Use(); }
                    else if (evt.keyCode == KeyCode.DownArrow || evt.keyCode == KeyCode.End) { ChangeLeaderboardPage(_leaderboard.PageCount); evt.Use(); }
                }
            }
            EnsureLeaderboardRowStyles();
            var heading = GUILayoutUtility.GetRect(0, 32, GUILayout.ExpandWidth(true));
            var headingText = text.LeaderboardTitle + " - " + _leaderboardTitle;
            GUI.Label(new Rect(heading.x, heading.y, heading.width - 40, heading.height),
                new GUIContent(headingText, headingText), _leaderboardHeadingStyle);
            var close = GUI.Button(new Rect(heading.xMax - 32, heading.y, 32, 32),
                new GUIContent("×", text.LeaderboardClose), GetSettingsIconButtonStyle());
            GUILayout.Label(text.LeaderboardMapInput, GetSettingsHelpStyle());
            GUILayout.BeginHorizontal();
            GUI.SetNextControlName("CMM_LeaderboardMap");
            _leaderboardMapInput = GUILayout.TextField(_leaderboardMapInput, 512, GetSettingsTextFieldStyle());
            if (GUILayout.Button(text.LeaderboardView, GetSettingsButtonStyle(), GUILayout.Width(82))) QueryLeaderboardInput();
            if (GUILayout.Button(text.LeaderboardPickMap, GetSettingsButtonStyle(), GUILayout.Width(175)))
            {
                WorkshopMapDirectory.EnsureInitialRefresh();
                _leaderboardPickingMap = true;
                GUI.FocusControl(null);
            }
            GUI.enabled = _leaderboardCurrentMapId != 0;
            if (GUILayout.Button(text.LeaderboardCurrentMap, GetSettingsButtonStyle(), GUILayout.Width(135)))
                LoadLeaderboardMap(_leaderboardCurrentMapId);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUI.enabled = canPage;
            var scope = GUILayout.Toolbar(_leaderboard.FriendsOnly ? 1 : 0,
                new[] { text.LeaderboardGlobal, text.LeaderboardFriends }, GetSettingsToolbarStyle(), GUILayout.Width(250));
            if ((scope == 1) != _leaderboard.FriendsOnly)
            {
                _leaderboard.SetFriendsOnly(scope == 1);
                _leaderboardLocatePending = false;
                _leaderboardScroll = Vector2.zero;
                GUI.FocusControl(null);
            }
            GUILayout.FlexibleSpace();
            GUI.enabled = canPage && _leaderboard.TotalCount > 0;
            if (GUILayout.Button(text.LeaderboardMine, GetSettingsButtonStyle(), GUILayout.Width(145)))
            {
                _leaderboard.LocateUser();
                _leaderboardLocatePending = true;
                _leaderboardScroll = Vector2.zero;
            }
            GUI.enabled = !busy && _leaderboard.WorkshopId != 0;
            if (GUILayout.Button(text.LeaderboardRefresh, GetSettingsButtonStyle(), GUILayout.Width(92)))
                LoadLeaderboardMap(_leaderboard.WorkshopId);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            var summary = _leaderboardInputError ? text.LeaderboardInvalidId :
                _leaderboard.FriendsOnly ? text.LeaderboardFriendsHelp : text.LeaderboardBestOnly;
            var participants = string.Format(CultureInfo.CurrentCulture,
                _leaderboard.FriendsOnly ? text.LeaderboardFriendsParticipants : text.LeaderboardParticipants, _leaderboard.TotalCount);
            var summaryRow = GUILayoutUtility.GetRect(0, 24, GUILayout.ExpandWidth(true));
            var countWidth = _leaderboardCountStyle.CalcSize(new GUIContent(participants)).x;
            GUI.Label(new Rect(summaryRow.x, summaryRow.y, summaryRow.width - countWidth - 16, summaryRow.height),
                new GUIContent(summary, summary), _leaderboardSummaryStyle);
            GUI.Label(new Rect(summaryRow.xMax - countWidth, summaryRow.y, countWidth, summaryRow.height),
                participants, _leaderboardCountStyle);
            var header = GUILayoutUtility.GetRect(0, 28, GUILayout.ExpandWidth(true));
            DrawLeaderboardRow(header, text.LeaderboardColumns[0], text.LeaderboardColumns[1], text.LeaderboardColumns[2], false, false, default(CSteamID));
            // Only the viewport participates in layout; row count must not resize the parent panel.
            var viewport = GUILayoutUtility.GetRect(0, 0, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            var content = new Rect(0, 0, Mathf.Max(1, viewport.width - GUI.skin.verticalScrollbar.fixedWidth - 4),
                Mathf.Max(viewport.height, _leaderboard.Rows.Count * 34));
            _leaderboardScroll = GUI.BeginScrollView(viewport, _leaderboardScroll, content, false, true);
            if (_leaderboard.Rows.Count == 0)
            {
                var message = text.LeaderboardStates[(int)_leaderboard.Status];
                if (_leaderboard.Status == LeaderboardStatus.Ready)
                    message = _leaderboard.FriendsOnly ? text.LeaderboardFriendsEmpty : text.LeaderboardEmpty;
                GUI.Label(content, message, _leaderboardEmptyStyle);
            }
            for (var i = 0; i < _leaderboard.Rows.Count; i++)
            {
                var row = _leaderboard.Rows[i];
                var own = row.m_steamIDUser == _leaderboard.LocalUser;
                var name = _leaderboard.Names[row.m_steamIDUser.m_SteamID];
                var rowRect = new Rect(content.x, content.y + i * 34, content.width, 34);
                DrawLeaderboardRow(rowRect,
                    row.m_nGlobalRank.ToString(CultureInfo.InvariantCulture),
                    name, FormatLeaderboardTime(row.m_nScore), own, i % 2 == 0, row.m_steamIDUser);
            }
            GUI.EndScrollView();
            if (evt.type == EventType.Repaint)
                SetLeaderboardSystemCursor(GUI.tooltip == text.LeaderboardProfileHelp);
            GUILayout.Space(8);
            var footer = GUILayoutUtility.GetRect(0, 30, GUILayout.ExpandWidth(true));
            const float paginationWidth = 689;
            var footerX = footer.x + (footer.width - paginationWidth) / 2;
            DrawLeaderboardPageButton(ref footerX, footer.y, 84, text.LeaderboardFirst, 1, canPage && _leaderboard.Page > 1);
            DrawLeaderboardPageButton(ref footerX, footer.y, 104, text.LeaderboardPrevious, _leaderboard.Page - 1, canPage && _leaderboard.Page > 1);
            GUI.enabled = true;
            GUI.Label(new Rect(footerX, footer.y, 135, 30),
                string.Format(CultureInfo.CurrentCulture, text.LeaderboardPage, _leaderboard.Page, _leaderboard.PageCount), _leaderboardPageStyle);
            footerX += 141;
            DrawLeaderboardPageButton(ref footerX, footer.y, 104, text.LeaderboardNext, _leaderboard.Page + 1, canPage && _leaderboard.Page < _leaderboard.PageCount);
            DrawLeaderboardPageButton(ref footerX, footer.y, 84, text.LeaderboardLast, _leaderboard.PageCount, canPage && _leaderboard.Page < _leaderboard.PageCount);
            footerX += 14;
            GUI.enabled = canPage;
            GUI.SetNextControlName("CMM_LeaderboardPage");
            _leaderboardPageInput = GUI.TextField(new Rect(footerX, footer.y, 58, 30), _leaderboardPageInput, 10, _leaderboardPageInputStyle);
            footerX += 64;
            if (GUI.Button(new Rect(footerX, footer.y, 70, 30), text.LeaderboardJump, GetSettingsButtonStyle())) JumpLeaderboardPage();
            GUI.enabled = true;
            if (close) CloseLeaderboard(true);
        }

        private static void DrawLeaderboardPageButton(ref float x, float y, float width, string label, int page, bool enabled)
        {
            GUI.enabled = enabled;
            if (GUI.Button(new Rect(x, y, width, 30), label, GetSettingsButtonStyle())) ChangeLeaderboardPage(page);
            x += width + 6;
        }

        private static void EnsureLeaderboardRowStyles()
        {
            if (_leaderboardRowStyle != null) return;
            _leaderboardRowStyle = new GUIStyle(GetSettingsLabelStyle());
            _leaderboardHeadingStyle = new GUIStyle(GetSettingsTitleStyle());
            _leaderboardSummaryStyle = new GUIStyle(GetSettingsHelpStyle());
            foreach (var style in new[] { _leaderboardRowStyle, _leaderboardHeadingStyle, _leaderboardSummaryStyle })
            {
                style.richText = false;
                style.wordWrap = false;
                style.clipping = TextClipping.Clip;
                style.alignment = TextAnchor.MiddleLeft;
            }
            _leaderboardCountStyle = new GUIStyle(_leaderboardSummaryStyle);
            _leaderboardCountStyle.alignment = TextAnchor.MiddleRight;
            _leaderboardNameStyle = new GUIStyle(_leaderboardRowStyle);
            _leaderboardNameStyle.padding.left += 80;
            _leaderboardNameStyle.padding.right += 160;
            _leaderboardNameStyle.hover.textColor = SettingsAccentColor;
            _leaderboardNameStyle.active.textColor = SettingsAccentColor;
            _leaderboardTimeStyle = new GUIStyle(_leaderboardRowStyle);
            _leaderboardTimeStyle.alignment = TextAnchor.MiddleRight;
            _leaderboardEmptyStyle = new GUIStyle(GetSettingsHelpStyle());
            _leaderboardEmptyStyle.alignment = TextAnchor.MiddleCenter;
            _leaderboardPageStyle = new GUIStyle(_leaderboardRowStyle);
            _leaderboardPageStyle.alignment = TextAnchor.MiddleCenter;
            _leaderboardPageInputStyle = new GUIStyle(GetSettingsTextFieldStyle());
            _leaderboardPageInputStyle.fixedHeight = 30;
            _leaderboardPageInputStyle.alignment = TextAnchor.MiddleCenter;
        }

        private static void DrawLeaderboardRow(Rect rect, string rank, string name, string time, bool own, bool alternate, CSteamID user)
        {
            if (own || alternate)
            {
                GUI.color = own ? new Color(0.33f, 0.19f, 0.08f) : SettingsNavigationPanelColor;
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            if (own) GUI.color = SettingsAccentColor;
            GUI.Label(new Rect(rect.x + 10, rect.y, 64, rect.height), rank, _leaderboardRowStyle);
            if (user.m_SteamID == 0)
                GUI.Label(new Rect(rect.x + 80, rect.y, rect.width - 240, rect.height), name, _leaderboardRowStyle);
            else if (GUI.Button(rect, new GUIContent(name, LeaderboardText.LeaderboardProfileHelp), _leaderboardNameStyle))
                SteamFriends.ActivateGameOverlayToWebPage("https://steamcommunity.com/profiles/" +
                    user.m_SteamID.ToString(CultureInfo.InvariantCulture) + "/");
            GUI.Label(new Rect(rect.xMax - 150, rect.y, 138, rect.height), time, _leaderboardTimeStyle);
            GUI.color = Color.white;
        }

        private static void SetLeaderboardSystemCursor(bool hovering)
        {
            if (Application.platform != RuntimePlatform.WindowsPlayer || IntPtr.Size != 8) return;
            LeaderboardSystemCursor.SetHovered(hovering && Application.isFocused && !_leaderboardOverlayActive);
            _leaderboardCursorFrame = Time.frameCount;
        }

        private static void OnLeaderboardOverlayActivated(GameOverlayActivated_t message)
        {
            _leaderboardOverlayActive = message.m_bActive != 0;
            if (_leaderboardOverlayActive) SetLeaderboardSystemCursor(false);
        }

        private static class LeaderboardSystemCursor
        {
            private const int WindowProcedureIndex = -4;
            private static readonly WindowProcedure Procedure = OnWindowMessage;
            private static readonly IntPtr ProcedurePointer = Marshal.GetFunctionPointerForDelegate(Procedure);
            private static IntPtr _window, _previousProcedure, _previousCursor, _hand;
            private static bool _hovered;

            [UnmanagedFunctionPointer(CallingConvention.Winapi)]
            private delegate IntPtr WindowProcedure(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

            [DllImport("user32.dll")]
            private static extern IntPtr GetActiveWindow();
            [DllImport("user32.dll", EntryPoint = "LoadCursorW")]
            private static extern IntPtr LoadCursor(IntPtr instance, IntPtr cursorName);
            [DllImport("user32.dll")]
            private static extern IntPtr SetCursor(IntPtr cursor);
            [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
            private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);
            [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
            private static extern IntPtr SetWindowLongPtr(IntPtr window, int index, IntPtr value);
            [DllImport("user32.dll", EntryPoint = "CallWindowProcW")]
            private static extern IntPtr CallWindowProc(IntPtr procedure, IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

            internal static void SetHovered(bool hovered)
            {
                if (hovered && _window == IntPtr.Zero)
                {
                    var window = GetActiveWindow();
                    if (window == IntPtr.Zero) return;
                    if (_hand == IntPtr.Zero) _hand = LoadCursor(IntPtr.Zero, new IntPtr(32649)); // IDC_HAND, shared.
                    if (_hand == IntPtr.Zero) return;
                    _previousProcedure = SetWindowLongPtr(window, WindowProcedureIndex, ProcedurePointer);
                    if (_previousProcedure == IntPtr.Zero) return;
                    _window = window;
                }
                if (_window == IntPtr.Zero) return;
                if (hovered)
                {
                    var previous = SetCursor(_hand);
                    if (!_hovered) _previousCursor = previous;
                    _hovered = true;
                }
                else
                {
                    if (_hovered) SetCursor(_previousCursor);
                    _hovered = false;
                    // Do not remove a newer window hook (for example, Steam's) from its message chain.
                    if (GetWindowLongPtr(_window, WindowProcedureIndex) == ProcedurePointer)
                    {
                        SetWindowLongPtr(_window, WindowProcedureIndex, _previousProcedure);
                        _window = IntPtr.Zero;
                    }
                }
            }

            private static IntPtr OnWindowMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam)
            {
                if (message == 0x08) SetHovered(false); // WM_KILLFOCUS, before background rendering can stop.
                // WM_SETCURSOR / HTCLIENT: retain the system hand while the mouse moves within the game.
                if (_hovered && message == 0x20 && (lParam.ToInt64() & 0xffff) == 1)
                {
                    SetCursor(_hand);
                    return new IntPtr(1);
                }
                if (!_hovered) SetHovered(false); // Detach when a newer hook has restored this one to the head.
                return CallWindowProc(_previousProcedure, window, message, wParam, lParam);
            }
        }

        internal static string FormatLeaderboardTime(int milliseconds)
        {
            var total = System.Math.Abs((long)milliseconds);
            var hours = total / 3600000;
            return (milliseconds < 0 ? "-" : "") +
                (hours > 0 ? hours.ToString(CultureInfo.InvariantCulture) + ":" : "") +
                (hours > 0 ? total / 60000 % 60 : total / 60000).ToString("00", CultureInfo.InvariantCulture) + ":" +
                (total / 1000 % 60).ToString("00", CultureInfo.InvariantCulture) + "." +
                (total % 1000).ToString("000", CultureInfo.InvariantCulture);
        }
    }
}
