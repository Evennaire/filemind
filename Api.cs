using CefSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WinEvents {
    // 后端API
    public class Api {

        public static void ResetConfig() {
            Properties.Settings.Default.Reset();
            Properties.Settings.Default.Save();
        }

        public static List<string> GetAllowedFolders() {
            System.Collections.Specialized.StringCollection allowedFolders = Properties.Settings.Default.AllowedFolders;
            if (allowedFolders != null) {
                return allowedFolders.Cast<string>().ToList();
            }
            else { return new List<string>(); }
        }

        public string GetCurrentState() {
            return "";
        }

        public void selectFolders(IJavascriptCallback callback) {
            Thread t = new Thread(
                new ThreadStart(
                    () => {
                        string selectedFolderPath = null;
                        using (var folderDialog = new FolderBrowserDialog()) {
                            if (folderDialog.ShowDialog() == DialogResult.OK) {
                                selectedFolderPath = folderDialog.SelectedPath;
                                callback.ExecuteAsync(selectedFolderPath);
                            }
                        }
                    }
                )
            );
            t.SetApartmentState(ApartmentState.STA);
            t.Start();

        }

        public async void InitializeDatabase(List<string> paths) {

            Console.WriteLine("Folders to initialize: ");
            paths.ForEach(p => Console.WriteLine(p));

            System.Collections.Specialized.StringCollection allowedFolders = Properties.Settings.Default.AllowedFolders;
            if (allowedFolders == null) {
                allowedFolders = new System.Collections.Specialized.StringCollection();
                paths.ForEach(p =>  allowedFolders.Add(p));
                Properties.Settings.Default.AllowedFolders = allowedFolders;
                Properties.Settings.Default.Save();
            }

            await Document.scan_file(paths);


            return;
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
