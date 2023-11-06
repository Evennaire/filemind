using CefSharp.WinForms;
using CefSharp;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.Threading;

namespace WinEvents {

    public partial class Form2_Init : Form {
        public Form2_Init() {
            InitializeComponent();
            //CefSharpSettings.
            //CefSharpSettings.WcfEnabled = true;
            //chromiumWebBrowser1.JavascriptObjectRepository.Register("jsEvent", new JsEvent(), isAsync: false, options: BindingOptions.DefaultBinder);

            chromiumWebBrowser1.Dock = DockStyle.Fill;


            chromiumWebBrowser1.JavascriptMessageReceived += OnBrowserJavascriptMessageReceived;



            // 注册Api
            CefSharpSettings.WcfEnabled = true;
            chromiumWebBrowser1.JavascriptObjectRepository.Settings.LegacyBindingEnabled = true;
            chromiumWebBrowser1.JavascriptObjectRepository.Register("api", new Api(), isAsync: false, options: BindingOptions.DefaultBinder);

        }

        public static bool check_initialized() {

            System.Collections.Specialized.StringCollection allowedFolders = Properties.Settings.Default.AllowedFolders;
            if (allowedFolders != null && allowedFolders.Count > 0) return true;
            return false;
        }


        // 网页传回消息
        private void OnBrowserJavascriptMessageReceived(object sender, JavascriptMessageReceivedEventArgs e) {
            var res_json = (string)e.Message;
            JObject res = JObject.Parse(res_json);
            string cmd = res["cmd"].ToString();
            if (cmd == "OK") {

            }

            // 调用网页js函数
            //string script = $"cancel_select({node_key});";
            //chromiumWebBrowser1.ExecuteScriptAsync(script);
        }


        public void init(JArray data) {
            List<Dictionary<string, object>> html_data = data.ToObject<List<Dictionary<string, object>>>();

            string elementsJson = JsonConvert.SerializeObject(html_data);
            byte[] elementsJsonBytes = Encoding.UTF8.GetBytes(elementsJson);
            string base64ElementsJson = Convert.ToBase64String(elementsJsonBytes);

            string htmlFilePath = "WinEvents.Form2_Init.htm";

            string html = Utils.GetEmbeddedResource(htmlFilePath);
            //html = html.Replace("/*ELEMENTS*/", base64ElementsJson);

            BrowserSettings settings = new BrowserSettings {
                DefaultEncoding = "utf-8"
            };

            chromiumWebBrowser1.BrowserSettings = settings;
            chromiumWebBrowser1.LoadHtml(html, base64Encode: true);
            //chromiumWebBrowser1.Load(htmlFileUrl);
            Console.WriteLine(Thread.CurrentThread.GetApartmentState());
        }



    }
}
