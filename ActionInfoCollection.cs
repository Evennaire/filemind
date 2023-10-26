using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace WinEvents
{
    public class ActionInfo
    {
        public string ActionName { get; set; }
        public string Content { get; set; }
        public bool IsStandardized { get; set; }
    }

    public class ActionInfoCollection
    {
        private List<ActionInfo> actions;

        public ActionInfoCollection()
        {
            actions = new List<ActionInfo>();
        }

        // 构造函数：解析原始响应并保存信息
        public ActionInfoCollection(string origin_response)
        {
            actions = new List<ActionInfo>();

            // 使用正则表达式提取信息
            string pattern = @"(\d+)\.\s?(.+?)\.?\s+Action\s?\d+:(.+?)\s+Type:\s?(standardized|non-standardized)\.?";
            MatchCollection matches = Regex.Matches(origin_response, pattern);

            foreach (Match match in matches)
            {               
                string content = match.Value;
                string actionName = match.Groups[2].Value;
                bool isStandardized = match.Groups[4].Value == "standardized";
                actions.Add(new ActionInfo
                {
                    ActionName = actionName,
                    Content = content,
                    IsStandardized = isStandardized
                });
            }
        }

        // 获得第i个action名称，返回string
        public string GetActionName(int index)
        {
            if (index >= 0 && index < actions.Count)
            {
                return actions[index].ActionName;
            }
            return null; 
        }

        // 获得第i个action可变/固定，返回一个bool值
        public bool IsActionStandardized(int index)
        {
            if (index >= 0 && index < actions.Count)
            {
                return actions[index].IsStandardized;
            }
            return false;
        }

        // 获取第i个action的gpt分析结果
        public string GetActionContent(int index)
        {
            if (index >= 0 && index < actions.Count)
            {
                return actions[index].Content;
            }
            return null;
        }

        public int GetActionCount() {
            return actions.Count;
        }

        //输出所有信息，用于debug
        public void printAll()
        {
            foreach(ActionInfo action in actions)
            {
                Console.WriteLine("name="+action.ActionName+"\ncontent="+action.Content+ "\nIsStandardized="+ action.IsStandardized.ToString()+"\n");
                Console.Out.Flush();
            }
        }
    }
}
