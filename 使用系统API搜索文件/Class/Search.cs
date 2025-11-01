using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace 使用系统API搜索文件
{
    /// <summary>
    /// 搜索类
    /// </summary>
    public class Search
    {
        /// <summary>
        /// 是否保持执行(标识符)
        /// </summary>
        public static bool isRunning { get; set; } = true;

        /// <summary>
        /// 公共搜索选项
        /// </summary>
        public class PublicSearchOptions
        {
            /// <summary>
            /// 检索关键词
            /// </summary>
            public string SearchPattern { get; set; } = "*";

            /// <summary>
            /// 是否递归搜索子目录
            /// </summary>
            public bool Recursive { get; set; } = true;

            /// <summary>
            /// 匹配结果是否忽略文件夹
            /// <list type="bullet">
            /// <item>不影响递归搜索</item>
            /// </list>
            /// </summary>
            public bool IgnoreFoder { get; set; } = true;

            /// <summary>
            /// 检索到新结果时候的回调
            /// <list type="bullet">
            /// <item>参数1：总结果列表</item>
            /// <item>参数2：新结果列表（可进行修改，修改结果会影响最终结果）</item>
            /// <item>参数3：当前检索到的目录路径</item>
            /// <item>返回值：继续标识符（true代表继续执行，false代表终止执行）</item>
            /// </list>
            /// </summary>
            public Func<List<string>, List<string>, string, bool> OnSearch { get; set; } = (newItems, totalItems, dir) => true;

        }

        public class GetFilesOptions : PublicSearchOptions
        {
            /// <summary>
            /// 要检索的目录列表
            /// <para>如果留空则表示检索计算机上的所有文件</para>
            /// /summary>
            public List<string> Dirs { get; set; } = new List<string>();

            /// <summary>
            /// 开始搜索前的回调
            /// <list type="bullet">
            /// <item>参数1：初始结果列表（可进行修改，修改结果会影响最终结果）</item>
            /// <item>返回值：继续标识符（true代表继续执行，false代表终止执行）</item>
            /// </list>
            /// </summary>
            public Func<List<string>, bool> OnBeforeStart = (totalItems) => true;

            /// <summary>
            /// 检索结束后的回调
            /// <list type="bullet">
            /// <item>参数1：结果列表（可进行修改，修改结果会影响最终结果）</item>
            /// <item>返回值：继续标识符（true代表继续执行，false代表终止执行）</item>
            /// </list>
            /// </summary>
            public Func<List<string>, bool> OnEnd { get; set; } = (totalItems) => true;

        }

        /// <summary>
        /// 获取指定目录下的文件(夹)列表
        /// </summary>
        /// <param name="options"></param>
        /// <returns></returns>
        public static List<string> GetFiles(GetFilesOptions options)
        {
            // 用于存储查询结果
            var list = new List<string>();

            // 调用开始前的回调，让回调判断是否继续执行
            isRunning = options.OnBeforeStart(list);

            if (!isRunning) return list;

            // 如果搜索参数为空则不进行搜索
            if (String.IsNullOrEmpty(options.SearchPattern)) return list;

            if (options.Dirs.Count() < 1)
            {
                // 如果指定的起始路径不存在，则从C盘开始查找
                // 获取磁盘
                options.Dirs.AddRange(Environment.GetLogicalDrives().ToList());
            }

            foreach (string dir in options.Dirs)
            {
                // 判断起始位置是否存在
                if (Directory.Exists(dir))
                {
                    // 如果指定的起始路径存在，则在该路径查找
                    SearchDirectory(new SearchDirectoryOptions
                    {
                        Dir = dir.ToString(),
                        SearchPattern = options.SearchPattern,
                        Recursive = options.Recursive,
                        IgnoreFoder = options.IgnoreFoder, 
                        result = list,
                        OnSearch = options.OnSearch
                    });
                }
            }


            // 调用结束时的回调，让回调处理搜索结果
            options.OnEnd.Invoke(list);

            return list;
        }


        /// <summary>
        /// 递归搜索木的配置选项
        /// </summary>
        public class SearchDirectoryOptions : PublicSearchOptions
        {
            public string Dir { get; set; }
            /// <summary>
            /// 结果列表引用，必须传入，用于更新结果
            /// </summary>
            public List<string> result { get; set; } = new List<string>();
            //public new required Func<List<string>, string, bool> OnSearch { get; set; }

        }

        /// <summary>
        /// 递归搜索目录
        /// </summary>
        private static void SearchDirectory(SearchDirectoryOptions options)
        {
            if (!isRunning) return;
            try
            {
                // 查找当前目录匹配的目录（搜索匹配参数不影响目录）
                List<string> folders = new List<string>(Directory.GetDirectories(options.Dir));
                // 查找当前目录匹配的文件
                List<string> files = new List<string>(Directory.GetFiles(options.Dir, options.SearchPattern));

                List<string> newList = (options.IgnoreFoder ? files : folders.Concat(files)).ToList();

                // 回调 (由于是递归，因此搜索到一个目录就会触发一次回调)
                isRunning = options.OnSearch.Invoke(newList, options.result, options.Dir);

                // 回调后在记录结果
                options.result.AddRange(newList);

                // 是否递归
                if (options.Recursive)
                {
                    foreach (var subDir in folders)
                    {
                        SearchDirectory(new SearchDirectoryOptions
                        {
                            Dir = subDir,
                            SearchPattern = options.SearchPattern,
                            Recursive = options.Recursive,
                            result = options.result,
                            OnSearch = options.OnSearch,
                        });
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
                // 忽略无权限访问的文件夹
            }
            catch (PathTooLongException)
            {
                // 忽略路径过长的情况
            }
            catch (Exception ex)
            {
                // 其他异常可根据需要记录
                Console.WriteLine($"[搜索警告] 访问 {options.Dir} 时出错: {ex.Message}");
            }
        }


    }

}
