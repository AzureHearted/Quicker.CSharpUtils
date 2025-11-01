using System.Text.RegularExpressions;
using System.IO;

namespace 使用系统API搜索文件
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var list = Search.GetFiles(new Search.GetFilesOptions
            {

            });

            Console.WriteLine($"最终结果：\n{String.Join("\n", list)}");
        }



        /// <summary>
        /// Quikcer的C#入口模块
        /// </summary>
        /// <remarks> 该方法仅Quikcer在C#模块可运行，且运行模式必须为：“普通模式v2(Roslyn)”以兼容较新C#语法，复制到Quicker时要将“Quicker.Public.StepContext context”改成“Quicker.Public.IStepContext context” </remarks>
        /// <param name="context">与表达式中的 _context 功能一致</param>
        /// <returns></returns>
        public static List<string> Exec(Quicker.Public.StepContext context)
        {
            List<string> Dirs = (List<string>)context.TryGetValue("dirs", new List<string>());
            string SearchPattern = context.TryGetValue("searchPattern", "*").ToString() ?? "*";
            bool Recursive = (bool)context.TryGetValue("recursive", false);
            bool IgnoreFoder = (bool)context.TryGetValue("ignoreFoder", true);

            Func<List<string>, bool> OnBeforeStart = (Func<List<string>, bool>)context.TryGetValue("onBeforeStart", new Func<List<string>, bool>((totalItems) => true));
            Func<List<string>, List<string>, string, bool> OnSearch = (Func<List<string>, List<string>, string, bool>)context.TryGetValue("onSearch", new Func<List<string>, List<string>, string, bool>((newItems, totalItems, dir) => true));
            Func<List<string>, bool> OnEnd = (Func<List<string>, bool>)context.TryGetValue("onEnd", new Func<List<string>, bool>((totalItems) => true));

            var list = Search.GetFiles(new Search.GetFilesOptions
            {
                Dirs = Dirs,
                Recursive = Recursive,
                SearchPattern = SearchPattern,
                IgnoreFoder = IgnoreFoder,
                OnBeforeStart = OnBeforeStart,
                OnSearch = OnSearch,
                OnEnd = OnEnd
            });

            return list;
        }

    }
}
