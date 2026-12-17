using System;
using System.Globalization;
using MindArena.Core.UI;
using MindArena.Core.Update;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// Full-featured In-App Update modal running on its own dedicated nested Canvas (sortingOrder 600):
    /// responsive centered card on phones & tablets, scrollable release notes, live APK download bar, and 1-tap install.
    /// </summary>
    public sealed class UpdateModalOverlay : MonoBehaviour
    {
        private AppUpdateManager _updater;
        private ReleaseInfo _release;
        private RectTransform _modal;
        private Text _statusText;
        private Image _progressFill;
        private Button _primaryBtn;
        private Text _primaryBtnText;
        private bool _awaitingPermissionRetry;

        public static void Show(Transform canvasRoot, AppUpdateManager updater, ReleaseInfo release)
        {
            var overlayRt = UIFactory.CreateSubCanvasOverlay(canvasRoot, "UpdateModalOverlay", 600);
            var modal = overlayRt.gameObject.AddComponent<UpdateModalOverlay>();
            modal.Init(updater, release);
        }

        private void Init(AppUpdateManager updater, ReleaseInfo release)
        {
            _updater = updater;
            _release = release;

            _updater.OnDownloadProgress += HandleProgress;
            _updater.OnInstallTriggered += HandleInstallResult;

            // Modal backdrop catches clicks so underlying UI cannot be accidentally tapped
            UIFactory.CreatePanel(transform, "Backdrop", new Color32(8, 10, 16, 224), stretch: true, raycast: true);

            _modal = UIFactory.CreatePanel(transform, "UpdateCard", UIFactory.Panel, stretch: false, raycast: false);
            _modal.anchorMin = new Vector2(0.5f, 0.5f);
            _modal.anchorMax = new Vector2(0.5f, 0.5f);
            _modal.pivot = new Vector2(0.5f, 0.5f);
            ApplyResponsiveModalSize();

            var v = UIFactory.CreateVBox(_modal, "UpdVBox", 14f, 28);
            UIFactory.Stretch(v);

            var badge = UIFactory.CreateText(v, "신규 버전 출시 감지 (GitHub Release)", 21, UIFactory.Emerald, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.SetLayoutHeight(badge, 32f);

            var title = UIFactory.CreateText(v, $"v{_updater.CurrentVersion}  →  {_release.TagName}", 36, UIFactory.Gold, TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true);
            UIFactory.SetLayoutHeight(title, 52f);

            var meta = UIFactory.CreateText(v, $"패키지: {_release.ApkFileName}  ({_release.ApkSizeMbText})", 20, UIFactory.TextMuted, TextAnchor.MiddleLeft, FontStyle.Normal, bestFit: true);
            UIFactory.SetLayoutHeight(meta, 32f);

            // Scrollable Release notes box
            var notesBox = UIFactory.CreatePanel(v, "NotesBox", UIFactory.PanelLight, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(notesBox, preferred: 360f, min: 200f, flexible: 1f);
            var (_, notesContent) = UIFactory.CreateScrollView(notesBox, "NotesScroll", 8f, 18);
            var nt = UIFactory.CreateText(notesContent, _release.ReleaseNotes, 21, UIFactory.TextMain, TextAnchor.UpperLeft);
            nt.verticalOverflow = VerticalWrapMode.Overflow;
            var nFitter = nt.gameObject.AddComponent<ContentSizeFitter>();
            nFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Progress bar
            var barBg = UIFactory.CreatePanel(v, "ProgressBg", UIFactory.PanelLight, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(barBg, 28f);
            var fillRt = UIFactory.CreatePanel(barBg, "ProgressFill", UIFactory.Emerald, stretch: false, raycast: false);
            fillRt.anchorMin = new Vector2(0, 0);
            fillRt.anchorMax = new Vector2(0, 1);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            _progressFill = fillRt.GetComponent<Image>();

            _statusText = UIFactory.CreateText(v, "아래 버튼을 누르면 최신 APK를 다운로드하고 설치 화면을 엽니다.", 20, UIFactory.TextMuted, TextAnchor.MiddleCenter, FontStyle.Normal, bestFit: true);
            UIFactory.SetLayoutHeight(_statusText, 54f);

            var btnRow = UIFactory.CreateHBox(v, "BtnRow", 14f, 80f);
            UIFactory.CreateButton(btnRow, "나중에", UIFactory.PanelLight, UIFactory.TextMuted, () =>
            {
                if (!_updater.IsDownloading) Destroy(gameObject);
            }, 23, 80f);

            _primaryBtn = UIFactory.CreateButton(btnRow, "다운로드 및 설치", UIFactory.Emerald, UIFactory.TextDark, OnPrimaryClicked, 24, 80f);
            _primaryBtnText = _primaryBtn.GetComponentInChildren<Text>();
        }

        private void ApplyResponsiveModalSize()
        {
            if (_modal == null) return;
            var safe = Screen.safeArea;
            var frame = ResponsiveLayoutMath.ComputeContentFrame(Screen.width, Screen.height, safe.x, safe.y, safe.width, safe.height);
            var m = ResponsiveLayoutMath.ComputeModalRect(frame, maxModalWidth: 940f, maxModalHeight: 1180f, widthRatio: 0.90f, heightRatio: 0.72f);
            _modal.sizeDelta = new Vector2(m.Width, m.Height);
            _modal.anchoredPosition = Vector2.zero;
        }

        private void OnPrimaryClicked()
        {
            if (_updater.IsDownloading) return;

            if (_awaitingPermissionRetry)
            {
                _statusText.text = "설치 화면을 다시 여는 중...";
                _updater.RetryInstallLastDownloaded(_release.HtmlUrl);
                return;
            }

            _primaryBtn.interactable = false;
            _primaryBtnText.text = "다운로드 중...";
            _statusText.color = UIFactory.Gold;
            _statusText.text = "GitHub 릴리즈에서 APK를 다운로드하고 있습니다...";
            _updater.DownloadAndInstall(_release);
        }

        private void HandleProgress(float progress, long downloadedBytes, long totalBytes)
        {
            if (_progressFill != null)
            {
                var rt = _progressFill.rectTransform;
                rt.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            }
            if (_statusText != null)
            {
                double dlMb = downloadedBytes / (1024.0 * 1024.0);
                double totMb = totalBytes > 0 ? totalBytes / (1024.0 * 1024.0) : 0;
                int pct = Mathf.RoundToInt(progress * 100f);
                _statusText.text = totMb > 0
                    ? $"다운로드 중... {pct}% ({dlMb.ToString("F1", CultureInfo.InvariantCulture)} / {totMb.ToString("F1", CultureInfo.InvariantCulture)} MB)"
                    : $"다운로드 중... {pct}% ({dlMb.ToString("F1", CultureInfo.InvariantCulture)} MB)";
            }
        }

        private void HandleInstallResult(bool ok, string msg)
        {
            _primaryBtn.interactable = true;
            if (msg == "NEED_PERMISSION")
            {
                _awaitingPermissionRetry = true;
                _statusText.color = UIFactory.Amber;
                _statusText.text = "Android 설정에서 '이 출처의 앱 설치 허용'을 켠 뒤 아래 [설치 계속하기]를 눌러주세요!";
                _primaryBtnText.text = "설치 계속하기";
                _primaryBtn.GetComponent<Image>().color = UIFactory.Gold;
            }
            else if (ok)
            {
                _awaitingPermissionRetry = true;
                _statusText.color = UIFactory.Emerald;
                _statusText.text = msg;
                _primaryBtnText.text = "설치 다시 열기";
            }
            else
            {
                _statusText.color = UIFactory.Crimson;
                _statusText.text = msg;
                _primaryBtnText.text = "다시 시도";
            }
        }

        private void OnDestroy()
        {
            if (_updater != null)
            {
                _updater.OnDownloadProgress -= HandleProgress;
                _updater.OnInstallTriggered -= HandleInstallResult;
            }
        }
    }
}
