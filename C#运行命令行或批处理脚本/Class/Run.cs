using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace C_运行命令行或批处理脚本
{
    /// <summary>
    /// 运行类
    /// </summary>
    public class Run
    {
        public static int LogMaxLine = 1000; // 日志数量上限
        public class RunOptions
        {
            public string Arguments { get; set; } = "";         // 执行参数
            public string? WorkingDirectory { get; set; }        // 工作目录
            public bool? UseShellExecute { get; set; } = false;  // 是否使用系统外壳启动
            public bool? RedirectStandardInput { get; set; } = false;
            public bool? RedirectStandardOutput { get; set; } = true;
            public bool? RedirectStandardError { get; set; } = true;
            public bool? CreateNoWindow { get; set; } = true;
            public Encoding? StandardInputEncoding { get; set; } = Encoding.Default;
            public Encoding? StandardOutputEncoding { get; set; } = Encoding.Default;
            public Encoding? StandardErrorEncoding { get; set; } = Encoding.Default;
            public Action<List<string>>? OnBeforeStart { get; set; } = null;    // 开始执行前的回调 (第一个参数为输出记录器，可以共回调内自行添加日志)
            public Action<string, List<string>>? OnOutput { get; set; } = null; // 输出回调 (第一个参数为控制台输出内容，第二个参数为输出记录器，可以共回调内自行添加日志)
            public Action<string, List<string>>? OnEnd { get; set; } = null;   // 结束回调 (第一个参数为控制台输出内容，第二个参数为输出记录器，可以共回调内自行添加日志)
        }

        /// <summary>
        /// 外部进程运行配置
        /// </summary>
        public class RunProcessOptions : RunOptions
        {
            public string FileName { get; set; } = "";           // 要执行的程序、脚本、文件路径
        }

        /// <summary>
        /// 运行
        /// </summary>
        /// <remarks>通用执行方法（最底层），核心方法：运行任意外部进程</remarks>
        /// <param name="options">选项</param>
        /// <param name="exitCode">
        /// <para>程序退出代码：</para>
        /// <list type="bullet">
        ///   <item><description>0 - 程序正常执行完成</description></item>
        ///   <item><description>1 - 发生未知错误或通用异常</description></item>
        ///   <item><description>2 - 文件未找到</description></item>
        ///   <item><description>3 - 参数错误</description></item>
        /// </list>
        /// </param>
        /// <returns></returns>
        public static string Process(RunProcessOptions options, out int exitCode)
        {

            // 是否显示控制台窗口
            var UseShellExecute = options.UseShellExecute ?? false;

            // 定义进程启动信息
            var psi = new ProcessStartInfo
            {
                FileName = options.FileName, // 要执行的程序路径
                Arguments = options.Arguments, // 执行参数
                WorkingDirectory = options.WorkingDirectory ?? Environment.CurrentDirectory, // 设置工作路径为工具路径
                UseShellExecute = UseShellExecute, // 是否使用系统外壳（Explorer）启动程序。默认 true（会继承环境变量但无法重定向输出），若想重定向输入输出，必须设为 false
                RedirectStandardInput = !UseShellExecute ? (options?.RedirectStandardInput ?? false) : false,
                RedirectStandardOutput = !UseShellExecute ? (options?.RedirectStandardOutput ?? true) : false, // 是否隐藏新窗口（仅在 UseShellExecute=false 时生效）
                RedirectStandardError = !UseShellExecute ? (options?.RedirectStandardError ?? true) : false, // 是否重定向标准输出流（stdout）
                CreateNoWindow = options?.CreateNoWindow ?? !UseShellExecute, // 是否重定向标准错误流（stderr）
                                                                              // **关键设置：告诉 C# 进程使用 UTF-8 编码来读取输出**
                                                                              // ImageMagick CLI 在较新版本和多数Linux系统默认使用UTF-8。
                                                                              // 如果 ImageMagick 运行在 Windows CMD/PowerShell 且输出是 GBK/GB2312/Big5，则可能需要其他编码。
                                                                              //StandardInputEncoding = options?.StandardInputEncoding ?? Encoding.Default, // 标准输入的编码格式
                StandardOutputEncoding = !UseShellExecute ? (options?.StandardOutputEncoding ?? (options?.RedirectStandardOutput ?? true ? Encoding.Default : null)) : null,// 标准输出的编码格式
                StandardErrorEncoding = !UseShellExecute ? (options?.StandardErrorEncoding ?? (options?.RedirectStandardError ?? true ? Encoding.Default : null)) : null, // 标准错误输出的编码格式

            };

            // 创建Process对象
            var process = new Process { StartInfo = psi };

            // 创建用于记录控制台输出日志的列表
            List<string> logBuilder = new List<string>();

            // 临时缓存最新输出
            string? latestLine = null;
            bool progressUpdated = false;


            // 定义输出来源

            // 回调处理
            void Handler(object? sender, DataReceivedEventArgs e)
            {
                string line = e.Data?.TrimEnd() ?? "";
                // 记录控制台输出内容
                if (string.IsNullOrWhiteSpace(line)) return;
                latestLine = line;      // 缓存当前输出内容
                progressUpdated = true; // 标记有更新


                // 记录输出结果                
                logBuilder.Add(line);

                //// 限制日志记录上限
                if (logBuilder.Count > LogMaxLine) logBuilder.RemoveAt(0);

                // ✅ 实时触发外部回调
                //options?.OnOutput?.Invoke(line);
            }

            // 设置添加控制台输出回调
            if (!UseShellExecute)
            {
                process.OutputDataReceived += Handler;
                process.ErrorDataReceived += Handler;
            }


            // 用于存储最终输出结果
            string result = "";

            // 开始运行前的回调
            options?.OnBeforeStart?.Invoke(logBuilder);

            try
            {
                // 开始运行
                process.Start();

                if (!UseShellExecute)
                {
                    // 开始读取输出的stdout
                    process.BeginOutputReadLine();
                    // 开始读取输出的stderr
                    process.BeginErrorReadLine();

                    // ✅ 延时更新循环
                    while (!process.HasExited)
                    {
                        if (progressUpdated)
                        {
                            progressUpdated = false;
                            if (latestLine != null)
                            {

                                // 记录输出结果
                                if (!logBuilder.Contains(latestLine))
                                    logBuilder.Add(latestLine);

                                // 限制日志记录上限
                                if (logBuilder.Count > LogMaxLine) logBuilder.RemoveAt(0);

                                // 在这里触发输出回调
                                options?.OnOutput?.Invoke(latestLine, logBuilder);

                                latestLine = null;
                            }
                        }
                        Thread.Sleep(50); // 稍微放大间隔减少CPU占用
                                          //await Task.Delay(50); // ✅ 非阻塞等待
                    }

                }

                // 等待程序运行结束
                process.WaitForExit();

                // 读取退出代码
                exitCode = process.ExitCode;

                result = String.Join("\n", logBuilder);
            }
            catch (Exception ex)
            {
                // 将异常信息加入输出
                string errMsg = $"[ERROR] {ex.Message}";
                logBuilder.Add(errMsg);

                // 调用结束回调
                Task.Run(() => options?.OnEnd?.Invoke(errMsg, logBuilder));

                // 退出代码设置为 1 表示异常结束
                exitCode = 1;

                return String.Join("\n", logBuilder); // 返回异常信息
            }
            finally
            {
                // 触发结束回调
                Task.Run(() => options?.OnEnd?.Invoke(latestLine ?? "", logBuilder));

                result = String.Join("\n", logBuilder);
            }

            // 返回控制台输出结果
            return result;



        }

        /// <summary>
        /// BAT 脚本运行配置
        /// </summary>
        public class RunBatScriptOptions : RunOptions
        {
            public string ScriptContent { get; set; } = "";           // bat脚本内容
        }

        /// <summary>
        /// 运行 BAT 脚本
        /// </summary>
        /// <param name="options">选项</param>
        /// <param name="exitCode">
        /// <para>程序退出代码：</para>
        /// <list type="bullet">
        ///   <item><description>0 - 程序正常执行完成</description></item>
        ///   <item><description>1 - 发生未知错误或通用异常</description></item>
        ///   <item><description>2 - 文件未找到</description></item>
        ///   <item><description>3 - 参数错误</description></item>
        /// </list>
        /// 其他值 可根据需要自定义
        /// </param>
        /// <returns></returns>
        public static string BatScript(RunBatScriptOptions options, out int exitCode)
        {
            // 生成临时 BAT 文件路径
            string tempBatPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".bat");


            var encoding = options.StandardInputEncoding ?? Encoding.Default;
            // 确保 UTF-8 文件不带 BOM
            if (encoding == Encoding.UTF8)
                encoding = new UTF8Encoding(false);

            try
            {
                // 将脚本内容写入临时文件
                File.WriteAllText(tempBatPath, options.ScriptContent, encoding);

                // 调用统一的 RunProcess 执行临时 BAT 文件
                var result = Process(new RunProcessOptions
                {
                    FileName = tempBatPath,   // 临时 BAT 文件
                    Arguments = options.Arguments, // 可选参数
                    WorkingDirectory = options.WorkingDirectory,
                    UseShellExecute = options.UseShellExecute,
                    RedirectStandardInput = options.RedirectStandardInput,
                    RedirectStandardOutput = options.RedirectStandardOutput,
                    RedirectStandardError = options.RedirectStandardError,
                    CreateNoWindow = options.CreateNoWindow,
                    //StandardInputEncoding = options.StandardInputEncoding,
                    StandardOutputEncoding = options.StandardOutputEncoding,
                    StandardErrorEncoding = options.StandardErrorEncoding,
                    OnBeforeStart = options.OnBeforeStart,
                    OnOutput = options.OnOutput,
                    OnEnd = options.OnEnd
                }, out exitCode);

                return result; // 返回结果
            }
            finally
            {
                // 运行结束后清除临时 BAT 文件
                if (File.Exists(tempBatPath))
                {
                    try { File.Delete(tempBatPath); } catch { /* 忽略删除异常 */ }
                }
            }
        }

        public class RunPowerShellOptions : RunOptions
        {
            public string ScriptContent { get; set; } = ""; // PowerShell 脚本内容
        }

        /// <summary>
        /// 运行 PowerShell 脚本内容
        /// </summary>
        /// <param name="options">选项</param>
        /// <param name="exitCode">
        /// <para>程序退出代码：</para>
        /// <list type="bullet">
        ///   <item><description>0 - 程序正常执行完成</description></item>
        ///   <item><description>1 - 发生未知错误或通用异常</description></item>
        ///   <item><description>2 - 文件未找到</description></item>
        ///   <item><description>3 - 参数错误</description></item>
        /// </list>
        /// 其他值 可根据需要自定义
        /// </param>
        /// <returns></returns>
        public static string PowerShell(RunPowerShellOptions options, out int exitCode)
        {
            // 生成临时 ps1 文件
            string tempPsPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".ps1");

            var encoding = options.StandardInputEncoding ?? Encoding.Default;
            // 确保 UTF-8 文件不带 BOM
            if (encoding == Encoding.UTF8)
                encoding = new UTF8Encoding(false);

            try
            {
                // 写入脚本内容
                File.WriteAllText(tempPsPath, options.ScriptContent, encoding);

                // 调用统一的 RunProcess 执行 PowerShell
                string result = Process(new RunProcessOptions
                {
                    FileName = "powershell.exe",                 // PowerShell 可执行程序
                    Arguments = $"-ExecutionPolicy Bypass -File \"{tempPsPath}\" {options.Arguments}", // 执行临时文件
                    WorkingDirectory = options.WorkingDirectory,
                    UseShellExecute = options.UseShellExecute,
                    RedirectStandardOutput = options.RedirectStandardOutput,
                    RedirectStandardError = options.RedirectStandardError,
                    CreateNoWindow = options.CreateNoWindow,
                    //StandardInputEncoding = options.StandardInputEncoding,
                    StandardOutputEncoding = Encoding.Default,
                    StandardErrorEncoding = Encoding.Default,
                    OnBeforeStart = options.OnBeforeStart,
                    OnOutput = options.OnOutput,
                    OnEnd = options.OnEnd
                }, out exitCode);

                return result;
            }
            finally
            {
                // 删除临时文件
                if (File.Exists(tempPsPath))
                {
                    try { File.Delete(tempPsPath); } catch { }
                }
            }
        }
    }

}
