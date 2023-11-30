using CefSharp.WinForms;
using CefSharp;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace WinEvents {
    public partial class Form4_Typeline : Form {
        public string SelectedOption { get; private set; }
        private Point lastClickLocation;
        public Form4_Typeline() {
            InitializeComponent();

            chromiumWebBrowser1.Dock = DockStyle.Fill;
            chromiumWebBrowser1.JavascriptMessageReceived += OnBrowserJavascriptMessageReceived;

            // 注册Api
            CefSharpSettings.WcfEnabled = true;
            chromiumWebBrowser1.JavascriptObjectRepository.Settings.LegacyBindingEnabled = true;
            chromiumWebBrowser1.JavascriptObjectRepository.Register("api", new Api(), isAsync: false, options: BindingOptions.DefaultBinder);

            //初始化鼠标位置
            this.MouseDown += (sender, e) => {
            lastClickLocation = e.Location;
        };
        }


        // 网页传回消息
        private void OnBrowserJavascriptMessageReceived(object sender, JavascriptMessageReceivedEventArgs e) {
            var res_json = (string)e.Message;
            JObject res = JObject.Parse(res_json);
            string cmd = res["cmd"].ToString();
            if (cmd == "OK") {
                SelectedOption = res["selectedOption"].ToString();
            // 关闭窗口
                this.Invoke((MethodInvoker) delegate {
                this.Close();
                });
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

            string htmlFilePath = "WinEvents.Form4_Typeline.html";

            string html = Utils.GetEmbeddedResource(htmlFilePath);
            html = html.Replace("/*ELEMENTS*/", base64ElementsJson);

            BrowserSettings settings = new BrowserSettings {
                DefaultEncoding = "utf-8"
            };
            chromiumWebBrowser1.BrowserSettings = settings;
            chromiumWebBrowser1.LoadHtml(html, base64Encode: true);
            //chromiumWebBrowser1.Load(htmlFileUrl);

        }
    }
}
