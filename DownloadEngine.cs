using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace BBKEasyRoot
{
    public class DownloadEngine
    {
        private readonly int _defaultThreadCount = Environment.ProcessorCount;
        private readonly long _minChunkSize = 1024 * 1024;
        private readonly long _maxChunkSize = 10 * 1024 * 1024;
        private readonly int _maxRetries = 3;
        private readonly int _timeout = 30000;

        public async Task<bool> DownloadFileAsync(string ftpUri, string localPath, Action<string> progressCallback = null)
        {
            try
            {

                Directory.CreateDirectory(Path.GetDirectoryName(localPath));
                
                progressCallback?.Invoke($"开始下载文件: {Path.GetFileName(ftpUri)}");
                

                long fileSize = await GetFileSizeAsync(ftpUri);
                if (fileSize <= 0)
                {
                    progressCallback?.Invoke("无法获取文件大小");
                    return false;
                }
                
                progressCallback?.Invoke($"文件大小: {FormatFileSize(fileSize)}");
                

                int threadCount = CalculateOptimalThreadCount(fileSize);
                progressCallback?.Invoke($"使用 {threadCount} 个线程下载");
                

                if (fileSize < _minChunkSize)
                {
                    return await DownloadSmallFileAsync(ftpUri, localPath, progressCallback);
                }
                
                return await DownloadLargeFileAsync(ftpUri, localPath, fileSize, threadCount, progressCallback);
            }
            catch (Exception ex)
            {
                progressCallback?.Invoke($"下载失败: {ex.Message}");
                return false;
            }
        }

        private async Task<long> GetFileSizeAsync(string ftpUri)
        {
            try
            {
                var request = CreateFtpRequest(ftpUri, WebRequestMethods.Ftp.GetFileSize);
                using (var response = (FtpWebResponse)await request.GetResponseAsync())
                {
                    return response.ContentLength;
                }
            }
            catch
            {
                return 0;
            }
        }

        private int CalculateOptimalThreadCount(long fileSize)
        {

            int cpuCores = _defaultThreadCount;
            
            if (fileSize < 10 * 1024 * 1024)
                return Math.Min(2, cpuCores);
            else if (fileSize < 100 * 1024 * 1024)
                return Math.Min(4, cpuCores);
            else
                return Math.Min(cpuCores, 8);
        }

        private async Task<bool> DownloadSmallFileAsync(string ftpUri, string localPath, Action<string> progressCallback)
        {
            try
            {
                var response = await DownloadChunkAsync(ftpUri, 0, -1, 0);
                if (response.Data == null) return false;
                
                await File.WriteAllBytesAsync(localPath, response.Data);
                progressCallback?.Invoke("下载完成");
                return true;
            }
            catch (Exception ex)
            {
                progressCallback?.Invoke($"下载失败: {ex.Message}");
                return false;
            }
        }

        private async Task<bool> DownloadLargeFileAsync(string ftpUri, string localPath, long fileSize, int threadCount, Action<string> progressCallback)
        {
            var chunks = new List<DownloadChunk>();
            long chunkSize = CalculateChunkSize(fileSize, threadCount);
            long downloadedBytes = 0;
            var progressLock = new object();
            

            for (int i = 0; i < threadCount; i++)
            {
                long startPos = i * chunkSize;
                long endPos = (i == threadCount - 1) ? fileSize - 1 : (startPos + chunkSize - 1);
                
                if (startPos < fileSize)
                {
                    chunks.Add(new DownloadChunk
                    {
                        StartPosition = startPos,
                        EndPosition = endPos,
                        ThreadId = i
                    });
                }
            }

            progressCallback?.Invoke($"文件分为 {chunks.Count} 个分块下载");
            

            string tempPath = localPath + ".tmp";
            using (var fileStream = new FileStream(tempPath, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite))
            {
                fileStream.SetLength(fileSize);
            }


            var downloadTasks = chunks.Select(async chunk =>
            {
                for (int retry = 0; retry < _maxRetries; retry++)
                {
                    try
                    {
                        var result = await DownloadChunkAsync(ftpUri, chunk.StartPosition, chunk.EndPosition, chunk.ThreadId);
                        if (result.Success && result.Data != null)
                        {

                            await WriteChunkToFileAsync(tempPath, chunk.StartPosition, result.Data);
                            
                            lock (progressLock)
                            {
                                downloadedBytes += result.Data.Length;
                                var progress = (double)downloadedBytes / fileSize * 100;
                                var speed = CalculateDownloadSpeed(downloadedBytes, DateTime.Now);
                                progressCallback?.Invoke($"进度: {progress:F1}% | 速度: {FormatSpeed(speed)} | 已下载: {FormatFileSize(downloadedBytes)}");
                            }
                            
                            chunk.Downloaded = true;
                            return;
                        }
                    }
                    catch (Exception ex)
                    {
                        if (retry == _maxRetries - 1)
                        {
                            progressCallback?.Invoke($"线程 {chunk.ThreadId} 下载失败: {ex.Message}");
                        }
                        else
                        {
                            await Task.Delay(1000 * (retry + 1));
                        }
                    }
                }
            });

            await Task.WhenAll(downloadTasks);
            
            bool allCompleted = chunks.All(c => c.Downloaded);
            if (allCompleted)
            {
                if (File.Exists(localPath))
                    File.Delete(localPath);
                File.Move(tempPath, localPath);
                progressCallback?.Invoke("✅ 下载完成！");
                return true;
            }
            else
            {
                File.Delete(tempPath);
                progressCallback?.Invoke("❌ 下载失败，部分分块未完成");
                return false;
            }
        }

        private long CalculateChunkSize(long fileSize, int threadCount)
        {
            long baseChunkSize = fileSize / threadCount;
            return Math.Max(_minChunkSize, Math.Min(_maxChunkSize, baseChunkSize));
        }

        private async Task<ChunkDownloadResult> DownloadChunkAsync(string ftpUri, long startPos, long endPos, int threadId)
        {
            try
            {
                var request = CreateFtpRequest(ftpUri, WebRequestMethods.Ftp.DownloadFile);
                
                if (endPos > 0)
                {
                    request.ContentOffset = startPos;

                    request.Headers.Add("Range", $"bytes={startPos}-{endPos}");
                }
                
                using (var response = (FtpWebResponse)await request.GetResponseAsync())
                using (var responseStream = response.GetResponseStream())
                using (var memoryStream = new MemoryStream())
                {
                    await responseStream.CopyToAsync(memoryStream);
                    return new ChunkDownloadResult
                    {
                        Success = true,
                        Data = memoryStream.ToArray(),
                        ThreadId = threadId
                    };
                }
            }
            catch (Exception)
            {
                return new ChunkDownloadResult { Success = false, ThreadId = threadId };
            }
        }

        private FtpWebRequest CreateFtpRequest(string ftpUri, string method)
        {
            var request = (FtpWebRequest)WebRequest.Create(ftpUri);
            request.Method = method;
            request.Credentials = new NetworkCredential("ghdown", "a7eSETypW5GS");
            request.UsePassive = true;
            request.UseBinary = true;
            request.EnableSsl = false;
            request.KeepAlive = false;
            request.Timeout = _timeout;
            
            return request;
        }

        private async Task WriteChunkToFileAsync(string filePath, long startPos, byte[] data)
        {
            using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite))
            {
                fileStream.Position = startPos;
                await fileStream.WriteAsync(data, 0, data.Length);
                await fileStream.FlushAsync();
            }
        }

        private double CalculateDownloadSpeed(long bytes, DateTime startTime)
        {
            var elapsed = (DateTime.Now - startTime).TotalSeconds;
            return elapsed > 0 ? bytes / elapsed : 0;
        }

        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:F1} {sizes[order]}";
        }

        private string FormatSpeed(double bytesPerSecond)
        {
            string[] sizes = { "B/s", "KB/s", "MB/s", "GB/s" };
            double speed = bytesPerSecond;
            int order = 0;
            while (speed >= 1024 && order < sizes.Length - 1)
            {
                order++;
                speed = speed / 1024;
            }
            return $"{speed:F1} {sizes[order]}";
        }

        private class DownloadChunk
        {
            public long StartPosition { get; set; }
            public long EndPosition { get; set; }
            public int ThreadId { get; set; }
            public bool Downloaded { get; set; }
        }

        private class ChunkDownloadResult
        {
            public bool Success { get; set; }
            public byte[]? Data { get; set; }
            public int ThreadId { get; set; }
        }
    }

    public class DownloadProgressInfo
    {
        public double Percentage { get; set; }
        public long DownloadedBytes { get; set; }
        public long TotalBytes { get; set; }
        public double Speed { get; set; }
        public string SpeedText { get; set; }
        public string DownloadedText { get; set; }
        public string TotalText { get; set; }
    }
}