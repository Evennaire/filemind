using CefSharp;
using CefSharp.DevTools.Network;
using Microsoft.Office.Interop.Excel;
using Newtonsoft.Json.Linq;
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

        public async void InitializeDatabase(List<string> paths, IJavascriptCallback callback) {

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

            await callback.ExecuteAsync();

            return;
        }

        public void ChatBot(string query, IJavascriptCallback callback) {
            Thread t = new Thread(
                new ThreadStart(
                    async () => {
                        Console.WriteLine("from user:" + query);
                        Dictionary<string, object> parameters = new Dictionary<string, object> {
                            { "string", query },
                        };

                        JObject result = await Utils.PostDataToApiAsync("http://127.0.0.1:5000/queryAgent", parameters);

                        if (result["status"].ToString() == "200") {
                            // 查询成功
                            JObject response = result["payload"] as JObject;
                            Console.WriteLine(response["answer"].ToString());
                            await callback.ExecuteAsync(response["answer"].ToString());
                        } else {
                            await callback.ExecuteAsync("Error: " + result["message"].ToString());
                        }
                    }
                )
            );
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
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
