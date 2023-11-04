using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WinEvents {
    // 后端API
    public class Api {

        public string GetCurrentState() {
            return "";
        }


        public string InitializeDatabase(List<string> paths) {
            

            Document.scan_file(paths);
            Console.WriteLine("scan files " + paths.First());


            return "Hello from C#!";
        }

        public string ChatBot(string query) {
            Console.WriteLine("from user:" + query);
            // 向量化
            // 查询数据库
            // 处理成展示结果
            string ans = "yes";
            return ans;
        }

        public string Fill(string file) {



            return "new_file";
        }


        public void AutoFill() {
            // 获取当前文档

            // 写回文档

            return;
        }



    }
}
