using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace MindArena.Network
{
    /// <summary>
    /// Zero-dependency native .NET ClientWebSocket wrapper for Unity Android / Desktop.
    /// Pumps incoming JSON frames onto Unity's main thread safely via Update().
    /// </summary>
    public sealed class MindArenaWebSocketClient : MonoBehaviour
    {
        public string ServerUrl = "ws://127.0.0.1:8080";
        public bool IsConnected => _ws != null && _ws.State == WebSocketState.Open;

        public event Action OnConnected;
        public event Action<string> OnDisconnected;
        public event Action<string> OnJsonMessage;

        private ClientWebSocket _ws;
        private CancellationTokenSource _cts;
        private readonly ConcurrentQueue<Action> _mainThreadQueue = new ConcurrentQueue<Action>();

        public async void Connect(string url = null)
        {
            if (!string.IsNullOrWhiteSpace(url))
                ServerUrl = url.Trim();

            await DisconnectInternalAsync();

            _cts = new CancellationTokenSource();
            _ws = new ClientWebSocket();

            try
            {
                await _ws.ConnectAsync(new Uri(ServerUrl), _cts.Token);
                _mainThreadQueue.Enqueue(() => OnConnected?.Invoke());
                _ = Task.Run(() => ReceiveLoopAsync(_cts.Token));
            }
            catch (Exception ex)
            {
                _mainThreadQueue.Enqueue(() => OnDisconnected?.Invoke($"연결 실패: {ex.Message}"));
            }
        }

        public async void SendJson(string json)
        {
            if (!IsConnected) return;
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                await _ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, _cts.Token);
            }
            catch (Exception ex)
            {
                _mainThreadQueue.Enqueue(() => OnDisconnected?.Invoke($"전송 오류: {ex.Message}"));
            }
        }

        public async void Disconnect()
        {
            await DisconnectInternalAsync();
            _mainThreadQueue.Enqueue(() => OnDisconnected?.Invoke("연결 종료"));
        }

        private async Task DisconnectInternalAsync()
        {
            try
            {
                _cts?.Cancel();
                if (_ws != null)
                {
                    if (_ws.State == WebSocketState.Open)
                        await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client closed", CancellationToken.None);
                    _ws.Dispose();
                    _ws = null;
                }
            }
            catch { /* ignore shutdown errors */ }
        }

        private async Task ReceiveLoopAsync(CancellationToken token)
        {
            var buffer = new byte[16384];
            var sb = new StringBuilder();
            try
            {
                while (_ws != null && _ws.State == WebSocketState.Open && !token.IsCancellationRequested)
                {
                    sb.Clear();
                    WebSocketReceiveResult res;
                    do
                    {
                        res = await _ws.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                        if (res.MessageType == WebSocketMessageType.Close)
                        {
                            _mainThreadQueue.Enqueue(() => OnDisconnected?.Invoke("서버가 연결을 종료했습니다."));
                            return;
                        }
                        sb.Append(Encoding.UTF8.GetString(buffer, 0, res.Count));
                    } while (!res.EndOfMessage);

                    string msg = sb.ToString();
                    _mainThreadQueue.Enqueue(() => OnJsonMessage?.Invoke(msg));
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                _mainThreadQueue.Enqueue(() => OnDisconnected?.Invoke($"수신 오류: {ex.Message}"));
            }
        }

        private void Update()
        {
            while (_mainThreadQueue.TryDequeue(out var act))
                act?.Invoke();
        }

        private void OnDestroy()
        {
            _cts?.Cancel();
            _ws?.Dispose();
        }
    }
}
