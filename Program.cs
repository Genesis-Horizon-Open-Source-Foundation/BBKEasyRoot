using System;
using System.IO;
using System.Net;
using System.Collections.Generic;
using System.Text.Json;
using System.Text;
using System.Diagnostics;

namespace BBKEasyRoot
{
    public class FtpConfig
    {
        public FTPConfig FTP { get; set; }
    }

    public class FTPConfig
    {
        public string Server { get; set; }
        public int Port { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
    }

    public static class StringExtensions
    {
        public static string Repeat(this string input, int count)
        {
            if (string.IsNullOrEmpty(input) || count <= 0)
                return string.Empty;
                
            var result = new StringBuilder();
            for (int i = 0; i < count; i++)
            {
                result.Append(input);
            }
            return result.ToString();
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=============================================");
            Console.WriteLine("+++++++++++BBKEasyRoot V1.0.0++++++++++++++++");
            Console.WriteLine("=============================================");
            Console.WriteLine("作者：huang1057 By GH Studio 和 PIPI By SourXe-EEBBK");
            Console.WriteLine("QQ Group:901696280 528309897 906400438");
            Console.WriteLine("=============================================");
            Console.WriteLine("注意：");
            Console.WriteLine("关于步步高家教机解除第三方软件安装限制免责声明");
            Console.WriteLine("协议更新日期：2022年2月6日");
            Console.WriteLine();
            Console.WriteLine("所有已经解除第三方软件安装限制的家教机都可以恢复到解除限制前之状态。");
            Console.WriteLine("解除第三方软件安装限制后，家教机可以无限制地安装第三方软件，需要家长加强对孩子的监管力度，避免孩子沉迷网络，影响学习；家教机自带的学习功能不受影响。");
            Console.WriteLine("您对家教机进行解除第三方软件安装限制之操作属于您的自愿行为，若在操作过程中由于操作不当等自身原因，导致出现家教机无法正常使用等异常情况，以及解除软件安装限制之后产生的一切后果将由您本人承担！");
            Console.WriteLine("如果您使用本工具包对家教机进行解除第三方软件安装限制之操作，即默认您同意本《免责声明》。");
            Console.WriteLine("=============================================");
            Console.WriteLine("1. 同意免责声明");
            Console.WriteLine("2. 不同意免责声明并退出");
            Console.WriteLine("=============================================");
            Console.WriteLine("请输入您的选择（1或2）：");
            string choice = Console.ReadLine();
            if (choice == "1")
            {
                Console.WriteLine("您已同意免责声明。");
                Menu menu = new Menu();
                menu.Show();
            }
            else if (choice == "2")
            {
                Console.WriteLine("您已不同意免责声明并退出。");
                Environment.Exit(0);
            }
            else
            {
                Console.WriteLine("无效的选择。");
                Main(args);
            }
        }

        public class Menu
        {
            public void Show()
            {
                Console.WriteLine("=============================================");
                Console.WriteLine("请选择您要执行的操作：");
                Console.WriteLine("1. 浏览在线刷机包列表");
                Console.WriteLine("2. 浏览本地刷机包列表");
                Console.WriteLine("3. 退出程序");
                Console.WriteLine("=============================================");
                Console.Write("请输入选择（1、2或3）：");
                
                string choice = Console.ReadLine();
                switch (choice)
                {
                    case "1":
                        ConnectToFTPServer();
                        break;
                    case "2":
                        BrowseLocalPackages();
                        break;
                    case "3":
                        Console.WriteLine("正在退出程序...");
                        Environment.Exit(0);
                        break;
                    default:
                        Console.WriteLine("无效的选择，请重新选择。");
                        Show();
                        break;
                }
            }

            private void ConnectToFTPServer()
            {
                try
                {
                    Console.WriteLine("正在连接到服务器...");


                    string configPath = Path.Combine(Directory.GetCurrentDirectory(), "config.json");
                    if (!File.Exists(configPath))
                    {
                        Console.WriteLine("错误：找不到配置文件");
                        return;
                    }
                    
                    string configJson = File.ReadAllText(configPath);
                    FtpConfig ftpConfig = JsonSerializer.Deserialize<FtpConfig>(configJson);
                    
                    if (ftpConfig?.FTP == null)
                    {
                        Console.WriteLine("错误：配置文件格式无效");
                        return;
                    }
                    
                    string ftpServer = ftpConfig.FTP.Server;
                    int port = ftpConfig.FTP.Port;
                    string username = ftpConfig.FTP.Username;
                    string password = ftpConfig.FTP.Password;
                    string directoryPath = "/";
                    
                    
                    FtpClient ftpClient = new FtpClient();
                    if (ftpClient.Connect(ftpServer, port, username, password))
                    {
                        ListFtpFiles(ftpClient, directoryPath);
                        ftpClient.Disconnect();
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"连接服务器时出错：{ex.Message}");
                }
                
                Console.WriteLine("\n按任意键返回主菜单...");
                Console.ReadKey();
                Show();
            }

            private void ListFtpFiles(FtpClient ftpClient, string directoryPath)
            {
                try
                {
                    List<string> files = ftpClient.GetFileList(directoryPath);
                    
                    if (files.Count == 0)
                    {
                        Console.WriteLine("该目录为空或没有权限访问。");
                        return;
                    }
                    
                    
                    for (int i = 0; i < files.Count; i++)
                    {
                        Console.WriteLine($"{i + 1}. {files[i]}");
                    }
                    
                    Console.WriteLine("=============================================");
                    Console.WriteLine($"共找到 {files.Count} 个刷机包");
                    Console.WriteLine("=============================================");
                    Console.WriteLine("请输入要下载的文件编号（输入0返回上一级）：");
                    
                    string input = Console.ReadLine();
                    int fileIndex;
                    
                    if (int.TryParse(input, out fileIndex))
                    {
                        if (fileIndex == 0)
                        {
                            string parentPath = Path.GetDirectoryName(directoryPath);
                            if (parentPath != null && parentPath != directoryPath)
                            {
                                ListFtpFiles(ftpClient, parentPath);
                            }
                            else
                            {
                                Show();
                            }
                        }
                        else if (fileIndex >= 1 && fileIndex <= files.Count)
                        {
                            string selectedFile = files[fileIndex - 1];
                            DownloadFile(ftpClient, directoryPath, selectedFile);
                        }
                        else
                        {
                            Console.WriteLine("无效的文件编号。");
                            ListFtpFiles(ftpClient, directoryPath);
                        }
                    }
                    else
                    {
                        Console.WriteLine("无效的输入。");
                        ListFtpFiles(ftpClient, directoryPath);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"获取文件列表时出错：{ex.Message}");
                }
            }

            private void BrowseLocalPackages()
            {
                try
                {
                    string downloadPath = Path.Combine(Directory.GetCurrentDirectory(), "TEMP", "Download");
                    
                    if (!Directory.Exists(downloadPath))
                    {
                        Console.WriteLine("本地刷机包目录不存在，正在创建...");
                        Directory.CreateDirectory(downloadPath);
                    }
                    
                    string[] files = Directory.GetFiles(downloadPath);
                    
                    if (files.Length == 0)
                    {
                        Console.WriteLine("本地刷机包目录为空。");
                        Console.WriteLine("请先从在线列表下载刷机包到本地。");
                        Console.WriteLine("\n按任意键返回主菜单...");
                        Console.ReadKey();
                        Show();
                        return;
                    }
                    
                    Console.WriteLine("=============================================");
                    Console.WriteLine("本地刷机包列表：");
                    Console.WriteLine("=============================================");
                    
                    for (int i = 0; i < files.Length; i++)
                    {
                        FileInfo fileInfo = new FileInfo(files[i]);
                        Console.WriteLine($"{i + 1}. {fileInfo.Name}");
                        Console.WriteLine($"   大小：{FormatFileSize(fileInfo.Length)}");
                        Console.WriteLine($"   修改时间：{fileInfo.LastWriteTime:yyyy-MM-dd HH:mm:ss}");
                        Console.WriteLine();
                    }
                    
                    Console.WriteLine("=============================================");
                    Console.WriteLine($"共找到 {files.Length} 个本地刷机包");
                    Console.WriteLine("=============================================");
                    Console.Write("请输入要选择的文件编号：");
                    string input = Console.ReadLine();
                    int selectedIndex;
                    
                    if (!int.TryParse(input, out selectedIndex) || selectedIndex < 1 || selectedIndex > files.Length)
                    {
                        Console.WriteLine("无效选择，返回主菜单。");
                        Console.WriteLine("\n按任意键返回主菜单...");
                        Console.ReadKey();
                        Show();
                        return;
                    }
                    
                    selectedIndex--; // 转换为0基索引
                    
                    Console.WriteLine($"已选择：{files[selectedIndex]}");
                    Console.WriteLine("=============================================");
                    Console.WriteLine("请选择操作：");
                    Console.WriteLine("1. 执行选中的刷机包");
                    Console.WriteLine("2. 删除选中的刷机包");
                    Console.WriteLine("3. 返回主菜单");
                    Console.Write("请输入选择（1、2或3）：");
                    
                    string choice = Console.ReadLine();
                    switch (choice)
                    {
                        case "1":
                            ExecuteLocalPackage(files);
                            break;
                        case "2":
                            DeleteLocalPackage(files);
                            break;
                        case "3":
                            return;
                        default:
                            Console.WriteLine("无效选择，请重新输入。");
                            Console.WriteLine("按任意键继续...");
                            Console.ReadKey();
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"浏览本地刷机包时出错：{ex.Message}");
                    Console.WriteLine("\n按任意键返回主菜单...");
                    Console.ReadKey();
                    Show();
                }
            }
            
            private void ExecuteLocalPackage(string[] files)
            {
                try
                {
                    Console.Write("请输入要执行的文件编号：");
                    string input = Console.ReadLine();
                    int fileIndex;
                    
                    if (int.TryParse(input, out fileIndex))
                    {
                        if (fileIndex >= 1 && fileIndex <= files.Length)
                        {
                            string selectedFile = files[fileIndex - 1];
                            string filePath = Path.Combine("TEMP", "Download", selectedFile);
                            
                            // 检查fwftools目录和fwf.exe文件是否存在
                            string fwfToolsPath = @"f:\BBKEasyRoot\fwftools";
                            string fwfExePath = Path.Combine(fwfToolsPath, "fwf.exe");
                            
                            if (!Directory.Exists(fwfToolsPath))
                            {
                                Console.WriteLine($"错误：fwftools目录不存在：{fwfToolsPath}");
                                Console.WriteLine("\n按任意键返回本地刷机包列表...");
                                Console.ReadKey();
                                BrowseLocalPackages();
                                return;
                            }
                            
                            if (!File.Exists(fwfExePath))
                            {
                                Console.WriteLine($"错误：fwf.exe文件不存在：{fwfExePath}");
                                Console.WriteLine("\n按任意键返回本地刷机包列表...");
                                Console.ReadKey();
                                BrowseLocalPackages();
                                return;
                            }
                            
                            // 构建执行命令
                            string command = $"\"{fwfExePath}\" \"{selectedFile}\"";
                            
                            Console.WriteLine($"正在执行刷机包：{selectedFile}");
                            Console.WriteLine($"执行命令：{command}");
                            Console.WriteLine("正在启动执行窗口...");
                            
                            // 启动新进程在新窗口中执行命令
                            ProcessStartInfo startInfo = new ProcessStartInfo
                            {
                                FileName = "cmd.exe",
                                Arguments = $"/c start cmd /k \"{command} & pause\"",
                                UseShellExecute = true,
                                CreateNoWindow = true
                            };
                            
                            Process.Start(startInfo);
                            
                            Console.WriteLine("刷机包执行窗口已启动，请查看新打开的命令行窗口。");
                            Console.WriteLine("\n按任意键返回本地刷机包列表...");
                            Console.ReadKey();
                            BrowseLocalPackages();
                        }
                        else
                        {
                            Console.WriteLine("无效的文件编号。");
                            Console.WriteLine("\n按任意键返回本地刷机包列表...");
                            Console.ReadKey();
                            BrowseLocalPackages();
                        }
                    }
                    else
                    {
                        Console.WriteLine("无效的输入。");
                        Console.WriteLine("\n按任意键返回本地刷机包列表...");
                        Console.ReadKey();
                        BrowseLocalPackages();
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"执行刷机包时出错：{ex.Message}");
                    Console.WriteLine("\n按任意键返回本地刷机包列表...");
                    Console.ReadKey();
                    BrowseLocalPackages();
                }
            }

            private void DeleteLocalPackage(string[] files)
            {
                try
                {
                    Console.Write("请输入要删除的文件编号：");
                    string input = Console.ReadLine();
                    int fileIndex;
                    
                    if (int.TryParse(input, out fileIndex))
                    {
                        if (fileIndex >= 1 && fileIndex <= files.Length)
                        {
                            string selectedFile = files[fileIndex - 1];
                            FileInfo fileInfo = new FileInfo(selectedFile);
                            
                            Console.WriteLine($"确定要删除文件：{fileInfo.Name} 吗？");
                            Console.Write("输入 'Y' 确认删除，其他任意键取消：");
                            
                            string confirm = Console.ReadLine();
                            if (confirm?.ToUpper() == "Y")
                            {
                                File.Delete(selectedFile);
                                Console.WriteLine($"文件 {fileInfo.Name} 已删除。");
                                Console.WriteLine("\n按任意键返回本地刷机包列表...");
                                Console.ReadKey();
                                BrowseLocalPackages();
                            }
                            else
                            {
                                Console.WriteLine("取消删除操作。");
                                Console.WriteLine("\n按任意键返回本地刷机包列表...");
                                Console.ReadKey();
                                BrowseLocalPackages();
                            }
                        }
                        else
                        {
                            Console.WriteLine("无效的文件编号。");
                            Console.WriteLine("\n按任意键返回本地刷机包列表...");
                            Console.ReadKey();
                            BrowseLocalPackages();
                        }
                    }
                    else
                    {
                        Console.WriteLine("无效的输入。");
                        Console.WriteLine("\n按任意键返回本地刷机包列表...");
                        Console.ReadKey();
                        BrowseLocalPackages();
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"删除文件时出错：{ex.Message}");
                    Console.WriteLine("\n按任意键返回本地刷机包列表...");
                    Console.ReadKey();
                    BrowseLocalPackages();
                }
            }

            private async void DownloadFile(FtpClient ftpClient, string directoryPath, string fileName)
            {
                try
                {
                    string downloadPath = Path.Combine(Directory.GetCurrentDirectory(), "TEMP", "Download");
                    Directory.CreateDirectory(downloadPath);
                    
                    string fullFilePath = directoryPath.EndsWith("/") ? directoryPath + fileName : directoryPath + "/" + fileName;
                    string ftpUri = $"ftp://{ftpClient.Host}:{ftpClient.Port}{fullFilePath}";
                    string localFilePath = Path.Combine(downloadPath, fileName);
                    
                    Console.WriteLine($"高速下载模式：{fileName}");
                    Console.WriteLine($"下载路径：{localFilePath}");
                    Console.WriteLine("=" .Repeat(50));
                    

                    var downloadEngine = new DownloadEngine();
                    bool success = await downloadEngine.DownloadFileAsync(ftpUri, localFilePath, progress => 
                    {
                        Console.WriteLine(progress);
                    });
                    
                    Console.WriteLine("=" .Repeat(50));
                    if (success)
                    {
                        Console.WriteLine($"文件 {fileName} 下载完成！");
                        FileInfo fileInfo = new FileInfo(localFilePath);
                        Console.WriteLine($"文件大小：{fileInfo.Length:N0} 字节 ({FormatFileSize(fileInfo.Length)})");
                        Console.WriteLine($"保存位置：{localFilePath}");
                    }
                    else
                    {
                        Console.WriteLine($"文件 {fileName} 下载失败！");
                    }
                    
                    Console.WriteLine("按任意键返回文件列表...");
                    Console.ReadKey();
                    ListFtpFiles(ftpClient, directoryPath);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"下载文件时出错：{ex.Message}");
                }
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
        }

        public class FtpClient
        {
            private FtpWebRequest? ftpRequest;
            private FtpWebResponse? ftpResponse;
            private string host = string.Empty;
            private string user = string.Empty;
            private string pass = string.Empty;
            private int port = 21;


            public string Host => host;
            public int Port => port;

            public bool Connect(string host, int port, string user, string pass)
            {
                try
                {
                    this.host = host;
                    this.user = user;
                    this.pass = pass;
                    this.port = port;
                    
                    string ftpUrl = $"ftp://{host}:{port}/";
                    FtpWebRequest testRequest = (FtpWebRequest)WebRequest.Create(ftpUrl);
                    testRequest.Method = WebRequestMethods.Ftp.ListDirectory;
                    
                    if (!string.IsNullOrEmpty(user))
                    {
                        testRequest.Credentials = new NetworkCredential(user, pass);
                    }
                    
                    using (FtpWebResponse response = (FtpWebResponse)testRequest.GetResponse())
                    {
                        Console.WriteLine($"成功连接到服务器");
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"连接服务器失败：{ex.Message}");
                    return false;
                }
            }

            public List<string> GetFileList(string directory)
            {
                List<string> files = new List<string>();
                
                try
                {
                    string ftpUrl = $"ftp://{host}:{port}{directory}";
                    ftpRequest = (FtpWebRequest)WebRequest.Create(ftpUrl);
                    ftpRequest.Method = WebRequestMethods.Ftp.ListDirectory;
                    
                    if (!string.IsNullOrEmpty(user))
                    {
                        ftpRequest.Credentials = new NetworkCredential(user, pass);
                    }
                    
                    using (ftpResponse = (FtpWebResponse)ftpRequest.GetResponse())
                    {
                        using (StreamReader reader = new StreamReader(ftpResponse.GetResponseStream()))
                        {
                            string line = reader.ReadLine();
                            while (!string.IsNullOrEmpty(line))
                            {
                                files.Add(line);
                                line = reader.ReadLine();
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"获取文件列表失败：{ex.Message}");
                }
                
                return files.Where(f => f != ".Recycle_bin").ToList();
            }

            public bool DownloadFile(string remoteFilePath, string localFilePath)
            {
                try
                {
                    string ftpUrl = $"ftp://{host}:{port}{remoteFilePath}";
                    ftpRequest = (FtpWebRequest)WebRequest.Create(ftpUrl);
                    ftpRequest.Method = WebRequestMethods.Ftp.DownloadFile;
                    
                    if (!string.IsNullOrEmpty(user))
                    {
                        ftpRequest.Credentials = new NetworkCredential(user, pass);
                    }
                    
                    using (ftpResponse = (FtpWebResponse)ftpRequest.GetResponse())
                    {
                        using (Stream ftpStream = ftpResponse.GetResponseStream())
                        using (Stream fileStream = File.Create(localFilePath))
                        {
                            byte[] buffer = new byte[1024];
                            int bytesRead;
                            long totalBytes = 0;
                            
                            while ((bytesRead = ftpStream.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                fileStream.Write(buffer, 0, bytesRead);
                                totalBytes += bytesRead;
                                
                                if (totalBytes % (1024 * 1024) == 0)
                                {
                                    Console.WriteLine($"已下载：{totalBytes / (1024 * 1024)} MB");
                                }
                            }
                        }
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"下载文件失败：{ex.Message}");
                    return false;
                }
            }

            public void Disconnect()
            {
                if (ftpResponse != null)
                {
                    ftpResponse.Close();
                }
                if (ftpRequest != null)
                {
                    ftpRequest.Abort();
                }
            }
        }
    }
}
