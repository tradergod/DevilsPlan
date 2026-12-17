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
    /// Diablo/WoW 9-slice gilded obsidian frame, ancient parchment scroll release notes, enlarged typography,
    /// live APK download bar, and 1-tap install.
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

            UIFactory.CreatePanel(transform, "Backdrop", new Color32(8, 10, 16, 228), stretch: true, raycast: true);

            _modal = UIFactory.CreateOrnamentalPanel(transform, "UpdateCard", Color.white, stretch: false, raycast: false);
            _modal.anchorMin = new Vector2(0.5f, 0.5f);
            _modal.anchorMax = new Vector2(0.5f, 0.5f);
            _modal.pivot = new Vector2(0.5f, 0.5f);
            ApplyResponsiveModalSize();

            var v = UIFactory.CreateVBox(_modal, "UpdVBox", 14f, 34);
            UIFactory.Stretch(v);

            var badge = UIFactory.CreateText(v, "신규 버전 출시 감지 (GitHub Release)", 26, UIFactory.Emerald, TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true);
            UIFactory.AddTextShadow(badge);
            UIFactory.SetLayoutHeight(badge, 38f);

            var title = UIFactory.CreateText(v, $"v{_updater.CurrentVersion}  →  {_release.TagName}", 42, UIFactory.Gold, TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true, minBestFit: 26);
            UIFactory.AddTextShadow(title, 2f, -2f);
            UIFactory.SetLayoutHeight(title, 58f);

            var meta = UIFactory.CreateText(v, $"패키지: {_release.ApkFileName}  ({_release.ApkSizeMbText})", 24, UIFactory.TextMain, TextAnchor.MiddleLeft, FontStyle.Normal, bestFit: true);
            UIFactory.SetLayoutHeight(meta, 38f);

            // Ancient Scroll (족자) Scrollable Release Notes Box
            var notesBox = UIFactory.CreateImage(v, "NotesBox", ArtLibrary.CardScrollParchment, Color.white,
                stretch: false, raycast: false, sliced: false, preserveAspect: false);
            UIFactory.SetLayoutHeight(notesBox, preferred: 380f, min: 220f, flexible: 1f);

            var scrollInset = new GameObject("NotesScrollInset", typeof(RectTransform));
            scrollInset.transform.SetParent(notesBox, false);
            var insetRt = scrollInset.GetComponent<RectTransform>();
            insetRt.anchorMin = new Vector2(0.085f, 0.14f);
            insetRt.anchorMax = new Vector2(0.915f, 0.86f);
            insetRt.offsetMin = Vector2.zero;
            insetRt.offsetMax = Vector2.zero;

            var (_, notesContent) = UIFactory.CreateScrollView(insetRt, "NotesScroll", 8f, 14);
            var nt = UIFactory.CreateText(notesContent, _release.ReleaseNotes, 26,
                ArtLibrary.CardScrollParchment != null ? UIFactory.TextScrollInk : UIFactory.TextMain,
                TextAnchor.UpperLeft, FontStyle.Bold);
            nt.verticalOverflow = VerticalWrapMode.Overflow;
            var nFitter = nt.gameObject.AddComponent<ContentSizeFitter>();
            nFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Progress bar
            var barBg = UIFactory.CreateOrnamentalPanel(v, "ProgressBg", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(barBg, 32f);
            var fillRt = UIFactory.CreatePanel(barBg, "ProgressFill", UIFactory.Emerald, stretch: false, raycast: false);
            fillRt.anchorMin = new Vector2(0, 0);
            fillRt.anchorMax = new Vector2(0, 1);
            fillRt.offsetMin = new Vector2(6, 6);
            fillRt.offsetMax = new Vector2(-6, -6);
            _progressFill = fillRt.GetComponent<Image>();

            _statusText = UIFactory.CreateText(v, "아래 버튼을 누르면 최신 APK를 다운로드하고 설치 화면을 엽니다.", 25, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Normal, bestFit: true);
            UIFactory.SetLayoutHeight(_statusText, 62f);

            var btnRow = UIFactory.CreateHBox(v, "BtnRow", 14f, 88f);
            UIFactory.CreateButton(btnRow, "나중에", UIFactory.PanelLight, UIFactory.TextMain, () =>
            {
                if (!_updater.IsDownloading) Destroy(gameObject);
            }, 27, 88f);

            _primaryBtn = UIFactory.CreateButton(btnRow, "다운로드 및 설치", UIFactory.Emerald, UIFactory.TextDark, OnPrimaryClicked, 28, 88f);
            _primaryBtnText = _primaryBtn.GetComponentInChildren<Text>();
        }

        private void ApplyResponsiveModalSize()
        {
            if (_modal == null) return;
            var safe = Screen.safeArea;
            var frame = ResponsiveLayoutMath.ComputeContentFrame(Screen.width, Screen.height, safe.x, safe.y, safe.width, safe.height);
            var m = ResponsiveLayoutMath.ComputeModalRect(frame, maxModalWidth: 940f, maxModalHeight: 1220f, widthRatio: 0.90f, heightRatio: 0.74f);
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
                UIFactory.ApplyButtonTheme(_primaryBtn.GetComponent<Image>(), _primaryBtnText, UIFactory.Gold, UIFactory.TextDark);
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
