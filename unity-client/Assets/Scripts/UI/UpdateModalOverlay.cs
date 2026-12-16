using System;
using System.Globalization;
using MindArena.Core.Update;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// Full-featured In-App Update modal: shows version diff, release notes,
    /// live APK download progress bar, Unknown Sources permission prompt, and 1-tap install.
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
            var go = new GameObject("UpdateModalOverlay", typeof(RectTransform));
            go.transform.SetParent(canvasRoot, false);
            UIFactory.Stretch(go.GetComponent<RectTransform>());
            var modal = go.AddComponent<UpdateModalOverlay>();
            modal.Init(updater, release);
        }

        private void Init(AppUpdateManager updater, ReleaseInfo release)
        {
            _updater = updater;
            _release = release;

            _updater.OnDownloadProgress += HandleProgress;
            _updater.OnInstallTriggered += HandleInstallResult;

            UIFactory.CreatePanel(transform, "Backdrop", new Color32(8, 10, 16, 224), true);
            _modal = UIFactory.CreatePanel(transform, "UpdateCard", UIFactory.Panel, false);
            _modal.anchorMin = new Vector2(0.06f, 0.20f);
            _modal.anchorMax = new Vector2(0.94f, 0.80f);
            _modal.offsetMin = Vector2.zero;
            _modal.offsetMax = Vector2.zero;

            var v = UIFactory.CreateVBox(_modal, "UpdVBox", 16f, 30);
            UIFactory.Stretch(v);

            var badge = UIFactory.CreateText(v, "🚀 신규 버전 출시 감지 (GitHub Release)", 22, UIFactory.Emerald, TextAnchor.MiddleLeft, FontStyle.Bold);
            badge.gameObject.AddComponent<LayoutElement>().minHeight = 34f;

            var title = UIFactory.CreateText(v, $"v{_updater.CurrentVersion}  →  {_release.TagName}", 38, UIFactory.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            title.gameObject.AddComponent<LayoutElement>().minHeight = 56f;

            var meta = UIFactory.CreateText(v, $"패키지: {_release.ApkFileName}  ({_release.ApkSizeMbText})", 22, UIFactory.TextMuted, TextAnchor.MiddleLeft);
            meta.gameObject.AddComponent<LayoutElement>().minHeight = 34f;

            // Release notes box
            var notesBox = UIFactory.CreatePanel(v, "NotesBox", UIFactory.PanelLight, false);
            notesBox.gameObject.AddComponent<LayoutElement>().minHeight = 290f;
            var nt = UIFactory.CreateText(notesBox, _release.ReleaseNotes, 22, UIFactory.TextMain, TextAnchor.UpperLeft);
            UIFactory.Stretch(nt.rectTransform, 18, 18);

            // Progress bar
            var barBg = UIFactory.CreatePanel(v, "ProgressBg", UIFactory.PanelLight, false);
            barBg.gameObject.AddComponent<LayoutElement>().minHeight = 30f;
            var fillRt = UIFactory.CreatePanel(barBg, "ProgressFill", UIFactory.Emerald, false);
            fillRt.anchorMin = new Vector2(0, 0);
            fillRt.anchorMax = new Vector2(0, 1);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            _progressFill = fillRt.GetComponent<Image>();

            _statusText = UIFactory.CreateText(v, "아래 버튼을 누르면 최신 APK를 다운로드하고 설치 화면을 엽니다.", 21, UIFactory.TextMuted, TextAnchor.MiddleCenter);
            _statusText.gameObject.AddComponent<LayoutElement>().minHeight = 52f;

            var btnRow = UIFactory.CreateHBox(v, "BtnRow", 14f, 84f);
            UIFactory.CreateButton(btnRow, "나중에", UIFactory.PanelLight, UIFactory.TextMuted, () =>
            {
                if (!_updater.IsDownloading) Destroy(gameObject);
            }, 24, 84f);

            _primaryBtn = UIFactory.CreateButton(btnRow, "다운로드 및 설치", UIFactory.Emerald, UIFactory.TextDark, OnPrimaryClicked, 26, 84f);
            _primaryBtnText = _primaryBtn.GetComponentInChildren<Text>();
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
