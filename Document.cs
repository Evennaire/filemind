using Microsoft.Office.Interop.Word;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WinEvents {
    public class Document {

        public string path;
        public string title;
        public string create;
        public string last_modified;
        public string summary;


        public static async Task<List<Document>> scan_file(List<string> allowed_dir_paths) {
            foreach (string dirPath in allowed_dir_paths) {
                // 获取文件夹下所有文件（包括子文件夹里的文件）列表
                Console.WriteLine("scanning " + dirPath);
                if (Directory.Exists(dirPath)) {
                    string[] files = Directory.GetFiles(dirPath, "*.*", SearchOption.AllDirectories);

                    foreach (string filePath in files) {
                        // 过滤文件类型或其他条件，以确定是否要处理文件
                        if (IsFileToProcess(filePath)) {

                            // 处理文件
                            Dictionary<string, object> parameters = new Dictionary<string, object> {
                                // { "param1", "stringParam1" },
                                // { "param2", "stringParam2" },
                                { "file", filePath }
                            };
                            JObject result = await Utils.PostDataToApiAsync("http://127.0.0.1:5000/processFile", parameters);
                            if (result["status"].ToString() == "200") {
                                // 读取成功
                                JObject structured_content = result["payload"] as JObject;
                                Console.WriteLine(structured_content);

                                IList<JToken> list = structured_content;
                                int vector_cnt = 0;
                                for (int i = 0; i < list.Count; i++) {
                                    JProperty sheet = (JProperty)list[i];
                                    string param_strings = "";
                                    foreach (JObject info in sheet.Value) {
                                        param_strings += "$FILEMIND$" + info.ToString();
                                        vector_cnt++;
                                    }
                                    parameters = new Dictionary<string, object> {
                                        { "string", param_strings }
                                    };
                                    await Utils.PostDataToApiAsync("http://127.0.0.1:5000/createEmbedding", parameters);
                                }
                                Console.WriteLine($"Processed: {filePath}, {vector_cnt} vectors added");
                            }
                            else {
                                // 读取失败
                            }
                        }
                    }
                } else {
                    Console.WriteLine($"Directory not found: {dirPath}");
                }
            }
            


            return null;
        }


        private static bool IsFileToProcess(string filePath) {
            // 在此处编写用于过滤文件的逻辑，例如文件类型检查
            // 如果要处理文件，返回 true，否则返回 false
            return filePath.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) ||
                filePath.EndsWith(".docx", StringComparison.OrdinalIgnoreCase);
        }

    }

}
