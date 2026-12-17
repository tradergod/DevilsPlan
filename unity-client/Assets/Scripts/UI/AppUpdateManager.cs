using System;
using System.Collections;
using System.IO;
using MindArena.Core.Update;
using UnityEngine;
using UnityEngine.Networking;

namespace MindArena.UI
{
    /// <summary>
    /// Handles GitHub Releases latest tag detection, streaming APK download to disk
    /// (DownloadHandlerFile), and native Android APK installation via ApkInstaller.
    /// </summary>
    public sealed class AppUpdateManager : MonoBehaviour
    {
        public string RepoOwner = UpdateCheckerCore.DefaultOwner;
        public string RepoName = UpdateCheckerCore.DefaultRepo;

        public bool IsChecking { get; private set; }
        public bool IsDownloading { get; private set; }
        public float DownloadProgress { get; private set; }
        public long DownloadedBytes { get; private set; }
        public UpdateCheckResult LastCheck { get; private set; }
        public string LastDownloadedFileName { get; private set; }

        public event Action<UpdateCheckResult> OnCheckCompleted;
        public event Action<float, long, long> OnDownloadProgress;
        public event Action<bool, string> OnInstallTriggered;

        public string CurrentVersion => string.IsNullOrWhiteSpace(Application.version) ? "0.5.0" : Application.version;

        public void CheckForUpdates()
        {
            if (IsChecking) return;
            StartCoroutine(CheckRoutine());
        }

        private IEnumerator CheckRoutine()
        {
            IsChecking = true;
            string url = UpdateCheckerCore.GetLatestReleaseApiUrl(RepoOwner, RepoName);

            using (var req = UnityWebRequest.Get(url))
            {
                req.SetRequestHeader("User-Agent", "MindArena-Android-Updater");
                req.SetRequestHeader("Accept", "application/vnd.github+json");
                req.timeout = 12;

                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    LastCheck = UpdateCheckerCore.EvaluateGitHubReleaseJson(CurrentVersion, req.downloadHandler.text);
                }
                else
                {
                    LastCheck = new UpdateCheckResult
                    {
                        Success = false,
                        CurrentVersion = CurrentVersion,
                        ErrorMessage = $"네트워크 오류: {req.error}"
                    };
                }
            }

            IsChecking = false;
            OnCheckCompleted?.Invoke(LastCheck);
        }

        public void DownloadAndInstall(ReleaseInfo release)
        {
            if (IsDownloading || release == null || !release.HasApk) return;
            StartCoroutine(DownloadAndInstallRoutine(release));
        }

        private IEnumerator DownloadAndInstallRoutine(ReleaseInfo release)
        {
            IsDownloading = true;
            DownloadProgress = 0f;
            DownloadedBytes = 0;

            string dir = GetTargetUpdateDir();
            Directory.CreateDirectory(dir);
            string fileName = string.IsNullOrEmpty(release.ApkFileName)
                ? $"MindArena-{release.TagName}.apk"
                : release.ApkFileName;
            string savePath = Path.Combine(dir, fileName);

            if (File.Exists(savePath))
            {
                try { File.Delete(savePath); } catch { /* ignore */ }
            }

            using (var req = new UnityWebRequest(release.ApkDownloadUrl, UnityWebRequest.kHttpVerbGET))
            {
                req.downloadHandler = new DownloadHandlerFile(savePath) { removeFileOnAbort = true };
                req.SetRequestHeader("User-Agent", "MindArena-Android-Updater");
                req.redirectLimit = 8;

                var op = req.SendWebRequest();
                while (!op.isDone)
                {
                    DownloadProgress = Mathf.Clamp01(req.downloadProgress);
                    DownloadedBytes = (long)req.downloadedBytes;
                    OnDownloadProgress?.Invoke(DownloadProgress, DownloadedBytes, release.ApkSizeBytes);
                    yield return null;
                }

                IsDownloading = false;

                if (req.result != UnityWebRequest.Result.Success)
                {
                    OnInstallTriggered?.Invoke(false, $"다운로드 실패: {req.error}");
                    yield break;
                }
            }

            DownloadProgress = 1f;
            LastDownloadedFileName = fileName;
            OnDownloadProgress?.Invoke(1f, release.ApkSizeBytes, release.ApkSizeBytes);

            TriggerInstall(fileName, release.HtmlUrl);
        }

        public void RetryInstallLastDownloaded(string fallbackHtmlUrl = null)
        {
            if (!string.IsNullOrEmpty(LastDownloadedFileName))
                TriggerInstall(LastDownloadedFileName, fallbackHtmlUrl);
        }

        private void TriggerInstall(string fileName, string fallbackHtmlUrl)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var installer = new AndroidJavaClass("com.mindarena.updater.ApkInstaller"))
                {
                    string res = installer.CallStatic<string>("installApk", activity, fileName);
                    if (res == "OK")
                    {
                        OnInstallTriggered?.Invoke(true, "Android 설치 화면이 열렸습니다. '업데이트(설치)'를 눌러 완료하세요!");
                    }
                    else if (res == "NEED_PERMISSION")
                    {
                        OnInstallTriggered?.Invoke(false, "NEED_PERMISSION");
                    }
                    else
                    {
                        OnInstallTriggered?.Invoke(false, "설치 실행 오류: " + res);
                    }
                }
            }
            catch (Exception ex)
            {
                OnInstallTriggered?.Invoke(false, "Android 설치 브리지 오류: " + ex.Message);
            }
#else
            // Desktop / Editor preview fallback
            if (!string.IsNullOrEmpty(fallbackHtmlUrl))
                Application.OpenURL(fallbackHtmlUrl);
            OnInstallTriggered?.Invoke(true, $"다운로드 완료 ({fileName}). Android 기기에서는 즉시 설치 화면이 열립니다.");
#endif
        }

        private static string GetTargetUpdateDir()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var installer = new AndroidJavaClass("com.mindarena.updater.ApkInstaller"))
                {
                    return installer.CallStatic<string>("getUpdateDirectory", activity);
                }
            }
            catch
            {
                return Path.Combine(Application.persistentDataPath, "updates");
            }
#else
            return Path.Combine(Application.persistentDataPath, "updates");
#endif
        }
    }
}
