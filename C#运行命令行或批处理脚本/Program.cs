using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace C_运行命令行或批处理脚本
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Run.Process(new Run.RunProcessOptions
            {
                FileName = "node",
                Arguments = "-v",
                UseShellExecute = false,
                CreateNoWindow = true,

            }, out int exitCode);
        }

        /// <summary>
        /// Quikcer的C#入口模块
        /// </summary>
        /// <remarks> 该方法仅Quikcer在C#模块可运行，且运行模式必须为：“普通模式v2(Roslyn)”以兼容较新C#语法，复制到Quicker时要将“Quicker.Public.StepContext context”改成“Quicker.Public.IStepContext context” </remarks>
        /// <param name="context">与表达式中的 _context 功能一致</param>
        /// <returns></returns>
        public static Dictionary<string, object> Exec(Quicker.Public.StepContext context)
        {
            var Method = context.TryGetValue("method", "run")?.ToString() ?? "run";
            var FileName = context.TryGetValue("fileName", "")?.ToString() ?? "";
            var ScriptContent = context.TryGetValue("scriptContent", "")?.ToString() ?? "";
            var Arguments = context.TryGetValue("arguments", "")?.ToString() ?? "";
            var WorkingDirectory = context.TryGetValue("workingDirectory", null)?.ToString() ?? null;
            var UseShellExecute = Convert.ToBoolean(context.TryGetValue("useShellExecute", false)); // 是否显示控制台窗口，如果开启，则不会有有stdout输出
            var InputEncoding = (Encoding)context.TryGetValue("standardInputEncoding", Encoding.Default); // 目前这个选项只影响bat脚本运行的情况
            var OutputEncoding = (Encoding)context.TryGetValue("standardOutputEncoding", Encoding.Default);

            Action<List<string>> OnBeforeStart = (Action<List<string>>)context.TryGetValue("onBeforeStart", new Action<List<string>>((lines) => { }));
            Action<string, List<string>> OnOutput = (Action<string, List<string>>)context.TryGetValue("onOutput", new Action<string, List<string>>((line, lines) => { }));
            Action<string, List<string>> OnEnd = (Action<string, List<string>>)context.TryGetValue("onEnd", new Action<string, List<string>>((line, lines) => { }));

            var LogMaxLine = Convert.ToInt32(context.TryGetValue("logMaxLine", 1000));

            Run.LogMaxLine = LogMaxLine;

            string stdout = "";
            int exitCode = 0;

            if (Method == "bat")
            {
                stdout = Run.BatScript(new Run.RunBatScriptOptions
                {
                    ScriptContent = ScriptContent,
                    Arguments = Arguments,
                    WorkingDirectory = WorkingDirectory ?? Path.GetDirectoryName(FileName),
                    UseShellExecute = UseShellExecute,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardInputEncoding = InputEncoding,
                    StandardOutputEncoding = OutputEncoding,
                    StandardErrorEncoding = OutputEncoding,  // 进度信息通常在这个流
                    OnBeforeStart = OnBeforeStart,          // 开始执行前的回调
                    OnOutput = OnOutput,                    // 控制台输出回调
                    OnEnd = OnEnd                           // 执行结束回调
                }, out exitCode);
            }
            else if (Method == "ps1")
            {
                stdout = Run.PowerShell(new Run.RunPowerShellOptions
                {
                    ScriptContent = ScriptContent,
                    Arguments = Arguments,
                    WorkingDirectory = WorkingDirectory ?? Path.GetDirectoryName(FileName),
                    UseShellExecute = UseShellExecute,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    //StandardInputEncoding = InputEncoding,
                    StandardOutputEncoding = OutputEncoding,
                    StandardErrorEncoding = OutputEncoding,  // 进度信息通常在这个流
                    OnOutput = OnOutput,                    // 控制台输出回调
                    OnEnd = OnEnd                           // 执行结束回调
                }, out exitCode);
            }
            else
            {
                stdout = Run.Process(new Run.RunProcessOptions
                {
                    FileName = FileName,
                    Arguments = Arguments,
                    WorkingDirectory = WorkingDirectory ?? Path.GetDirectoryName(FileName),
                    UseShellExecute = UseShellExecute,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    //StandardInputEncoding = InputEncoding,
                    StandardOutputEncoding = OutputEncoding,
                    StandardErrorEncoding = OutputEncoding,  // 进度信息通常在这个流
                    OnOutput = OnOutput,                    // 控制台输出回调
                    OnEnd = OnEnd                           // 执行结束回调
                }, out exitCode);
            }

            var result = new Dictionary<string, object>
            {
                ["stdout"] = stdout ?? "",
                ["exitCode"] = exitCode
            };

            return result;

        }

    }

}
