using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Collections.Generic;
using System;
using System.Net;
using System.Text;
using Fleck;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using SharpToken;
using System.Net.Http;

namespace WinEvents {
    static class Utils {
        static public string process_name = "WinEvents";
        static public string window_name = "TaskMind";
        static public string root_dir = Application.StartupPath;
        static public string log_dir = Path.Combine(Application.StartupPath, ".\\log\\");
        static public string res_dir = Path.Combine(Application.StartupPath, ".\\resource\\");
        static public string screenshot_prefix = "log_";
        static public string screenshot_suffix = "_cap.jpg";
        static public string screenshot_diff_prefix = "diff_";
        static public string global_log_path = Path.Combine(Application.StartupPath, ".\\log\\", "log.txt");

        static public ChromeExtension extension = null;

        static public bool print_to_log_file = false;
        static public bool call_gpt = true;
        static public bool do_prompt_reflection = true;

        static public int max_iter_num = 100;

        // dp for loop extraction online
        static public int WINDOW_SIZE = 50;

        static public ManualResetEvent manualResetEvent = new ManualResetEvent(false);
        static public SemaphoreSlim semaphore = new SemaphoreSlim(0);
        static public int waiting_cnt = 0;

        static public Stopwatch stopwatch = new Stopwatch();
        static public StreamWriter logWriter = null;

        
        // status trigger
        static public bool recording = false;
        static public bool selecting = false;
        static public bool automating = false;
        static public bool getting_uitree = false;


        // 规定没有参数的操作，不可能为standard
        static public List<string> operation_no_param = new List<string> {
            Operation.Copy.ToString(),
            Operation.Paste.ToString(),
            Operation.Cut.ToString(),
            Operation.Enter.ToString(),
        };


        public static class Config {
            public static int wait_seconds_between_iter = 0;
        }


        // 方法：从嵌入的资源中读取内容
        public static string GetEmbeddedResource(string resourceName) {
            var assembly = Assembly.GetExecutingAssembly();
            var resourceStream = assembly.GetManifestResourceStream(resourceName);

            using (var reader = new StreamReader(resourceStream)) {
                return reader.ReadToEnd();
            }
        }

        static public void append_file(string file_path, string new_line) {
            
            try {
                if (!File.Exists(file_path)) {
                    using (FileStream fs = File.Create(file_path)) { }
                    //Console.WriteLine("File created.");
                }
                using (StreamWriter writer = File.AppendText(file_path)) {
                    writer.WriteLine("=============================================");
                    writer.WriteLine(new_line);
                    writer.Flush();
                }

            } catch (Exception ex) {
                Console.WriteLine($"An error occurred: {ex.Message}");
                Console.Out.Flush();
            }
        }

        static public void write_json(string file_path, JToken json) {
            StreamWriter streamWriter = File.CreateText(file_path);
            JsonWriter jsonWriter = new JsonTextWriter(streamWriter);
            jsonWriter.Formatting = Formatting.Indented;
            json.WriteTo(jsonWriter);
            jsonWriter.Flush();
            streamWriter.Close();
        }


        static public JToken read_json(string file_path) {
            JsonSerializerSettings settings = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.All, MaxDepth = 128 };
            JsonSerializer _jsonSerializer = JsonSerializer.Create(settings);


            using (StreamReader file = File.OpenText(file_path)) {
                string file_content = file.ReadToEnd();
                if (file_content == "") { return new JArray(); }
                return (JToken)JsonConvert.DeserializeObject<JToken>(file_content, settings).ToObject(typeof(object), _jsonSerializer);
            }

        }

        static public JArray List2JArray(List<JObject> list) {
            JArray res = new JArray();
            try {
                foreach (JObject obj in list) { // todo：集合已修改，可能无法执行枚举操作
                    res.Add(obj);
                }
            } catch (Exception e) { }
            
            return res;
        }


        static public async Task<JObject> PostDataToApiAsync(string apiUrl, Dictionary<string, object> parameters=null) {
            using (var client = new HttpClient())
            using (var content = new MultipartFormDataContent()) {
                if (parameters != null) {
                    foreach (var parameter in parameters) {
                        if (parameter.Key.ToLower().Contains("file") && parameter.Value is string filePath) {

                            var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                            var fileContent = new StreamContent(fileStream);
                            content.Add(fileContent, parameter.Key, Path.GetFileName(filePath));
                        } else if (parameter.Value is string stringValue) {

                            content.Add(new StringContent(stringValue), parameter.Key);
                        }
                    }
                }

                var response = await client.PostAsync(apiUrl, content); // 异步POST请求
                if (response.IsSuccessStatusCode) {
                    string content_string = await response.Content.ReadAsStringAsync();
                    JObject content_obj = JObject.Parse(content_string);
                    return content_obj;
                } else {

                    throw new HttpRequestException("HTTP request failed with status code: " + response.StatusCode);
                }
            }
        }


        public class GPT {
            //REMOVED_SECRET // PCG
            public static List<string> apiKey = new List<string> {
                "REMOVED_SECRET", // 自己的
                "REMOVED_SECRET", // taobao
            };
            public static int token_limit_4 = 8192;

            public static void load_apikey() {
                string apikey_file_0 = Path.Combine(res_dir, "apikey0.txt");
                try {
                    apiKey[0] = File.ReadAllText(apikey_file_0).Trim();
                    Console.WriteLine("Loaded API Key 0: " + apiKey[0]);
                    Console.Out.Flush();
                } catch (Exception e) {
                    Console.WriteLine("Error loading API Key 0: " + e.Message);
                    Console.Out.Flush();
                    return;
                }

                string apikey_file_1 = Path.Combine(res_dir, "apikey1.txt");
                try {
                    apiKey[1] = File.ReadAllText(apikey_file_1).Trim();
                    Console.WriteLine("Loaded API Key 1: " + apiKey[1]);
                    Console.Out.Flush();
                } catch (Exception e) {
                    Console.WriteLine("Error loading API Key 1: " + e.Message);
                    Console.Out.Flush();
                    return;
                }
            }

            public static int get_token_num(string prompt) {
                var encoding = GptEncoding.GetEncodingForModel("gpt-4");
                var encoded = encoding.Encode(prompt); // Output: [9906, 11, 1917, 0]
                return encoded.Count;
            }

            public static string call_gpt_4(string prompt, int max_tokens=2048, int api_idx=0) {
                int token_num = get_token_num(prompt);
                Console.WriteLine("token num: " + token_num);
                Console.Out.Flush();
                if (token_num > token_limit_4) {
                    Console.Error.WriteLine("callGPT错误：token长度超过限制");
                    Console.Out.Flush();
                    return "";
                }
                if (!call_gpt) return "";
                var endpoint = "https://api.openai.com/v1/chat/completions";

                var request = (HttpWebRequest)WebRequest.Create(endpoint);
                request.Method = "POST";
                request.Headers["Authorization"] = "Bearer " + apiKey[api_idx];
                request.ContentType = "application/json";
                request.Timeout = 10 * 60 * 1000; // 设置超时时间，单位为毫秒 10分钟

                JObject messages = new JObject() {
                    { "role", "user"},
                    { "content", prompt},
                };

                JObject request_obj = new JObject() {
                    { "model" , "gpt-4-0613"},
                    { "messages", new JArray() {messages } },
                    { "temperature", 1 },
                    { "max_tokens", max_tokens },
                    { "top_p", 0.7 },
                    { "frequency_penalty", 0},
                    { "presence_penalty", 0},
                };

                //Console.WriteLine(request_obj);

                string requestBody = request_obj.ToString();

                Console.WriteLine($"Request to GPT {api_idx}: {apiKey[api_idx]} " + requestBody);
                Console.Out.Flush();

                byte[] byteArray = Encoding.UTF8.GetBytes(requestBody);
                request.ContentLength = byteArray.Length;

                using (Stream dataStream = request.GetRequestStream()) {
                    dataStream.Write(byteArray, 0, byteArray.Length);
                }

                try {
                    using (WebResponse response = request.GetResponse()) {
                        using (Stream responseStream = response.GetResponseStream()) {
                            using (StreamReader reader = new StreamReader(responseStream)) {
                                string responseJson = reader.ReadToEnd();
                                Console.WriteLine($"Response from GPT {api_idx}: {apiKey[api_idx]} " + responseJson);
                                Console.Out.Flush();
                                JObject res = JObject.Parse(responseJson);
                                return res["choices"][0]["message"]["content"].ToString();
                            }
                        }
                    }
                } catch (WebException ex) {
                    if (ex.Response == null) {
                        Console.WriteLine(ex);
                        Console.Out.Flush();
                        return "";
                    }
                    using (WebResponse response = ex.Response) {
                        using (Stream responseStream = response.GetResponseStream()) {
                            using (StreamReader reader = new StreamReader(responseStream)) {
                                string errorJson = reader.ReadToEnd();
                                Console.WriteLine(errorJson);
                                Console.Out.Flush();
                                try {
                                    JObject error = JObject.Parse(errorJson);
                                    if (error["error"]["code"].ToString() == "rate_limit_exceeded") {
                                        Thread.Sleep(3000);
                                        return call_gpt_4(prompt);
                                    }
                                } catch {
                                    Console.Error.WriteLine("GPT结果解析错误");
                                    Console.Out.Flush();
                                }

                                return "";
                            }
                        }
                    }
                }
            }

            public static string call_gpt_4(JArray messages, double temperature, double top_p, int api_idx = 0)
            {
                //统计messages的字符
                string total_str = "";
                foreach (JObject message in messages){
                    if (message["content"] != null){
                        string content = message["content"].ToString();
                        total_str += content;
                    }
                    else{
                        Console.Error.WriteLine("error: call_gpt_4时消息格式不正确, message=" + message);
                        Console.Out.Flush();
                        return "";
                    }
                }
                //判断是否超过token长度限制
                int token_num = get_token_num(total_str);
                Console.WriteLine("token num: " + token_num);
                Console.Out.Flush();
                if (token_num > token_limit_4)
                {
                    Console.Error.WriteLine("callGPT错误：token长度超过限制");
                    Console.Out.Flush();
                    return "";
                }
                if (!call_gpt) return "";

                var endpoint = "https://api.openai.com/v1/chat/completions";

                //构造request
                var request = (HttpWebRequest)WebRequest.Create(endpoint);
                request.Method = "POST";
                request.Headers["Authorization"] = "Bearer " + apiKey[api_idx];
                request.ContentType = "application/json";
                request.Timeout = 10 * 60 * 1000; // 设置超时时间，单位为毫秒 10分钟


                JObject request_obj = new JObject() {
                    { "model" , "gpt-4-0613"},
                    { "messages", messages },
                    { "temperature", temperature }, //0.2
                    { "max_tokens", 2048 },
                    { "top_p", top_p }, //0.1
                    { "frequency_penalty", 0},
                    { "presence_penalty", 0},
                };

                //Console.WriteLine(request_obj);

                string requestBody = request_obj.ToString();

                Console.WriteLine($"Request to GPT {api_idx}: {apiKey[api_idx]} " + requestBody);
                Console.Out.Flush();

                byte[] byteArray = Encoding.UTF8.GetBytes(requestBody);
                request.ContentLength = byteArray.Length;

                using (Stream dataStream = request.GetRequestStream())
                {
                    dataStream.Write(byteArray, 0, byteArray.Length);
                }

                try
                {
                    using (WebResponse response = request.GetResponse())
                    {
                        using (Stream responseStream = response.GetResponseStream())
                        {
                            using (StreamReader reader = new StreamReader(responseStream))
                            {
                                string responseJson = reader.ReadToEnd();
                                Console.WriteLine($"Response from GPT {api_idx}: {apiKey[api_idx]} " + responseJson);
                                Console.Out.Flush();
                                JObject res = JObject.Parse(responseJson);
                                return res["choices"][0]["message"]["content"].ToString();
                            }
                        }
                    }
                }
                catch (WebException ex)
                {
                    if (ex.Response == null)
                    {
                        Console.WriteLine(ex);
                        Console.Out.Flush();
                        return "";
                    }
                    using (WebResponse response = ex.Response)
                    {
                        using (Stream responseStream = response.GetResponseStream())
                        {
                            using (StreamReader reader = new StreamReader(responseStream))
                            {
                                string errorJson = reader.ReadToEnd();
                                Console.WriteLine(errorJson);
                                Console.Out.Flush();
                                JObject error = JObject.Parse(errorJson);
                                try { 
                                    if (error["error"]["code"].ToString() == "rate_limit_exceeded")
                                    {
                                        Thread.Sleep(3000);
                                        return call_gpt_4(messages, temperature, top_p);
                                    }
                                } catch {
                                    Console.Error.WriteLine("GPT结果解析错误");
                                    Console.Out.Flush();
                                }

                                return "";
                            }
                        }
                    }
                }
            }

            public static string call_gpt_35(string prompt, int max_tokens=2048, int api_idx = 0) {
                Console.WriteLine("token num: " + get_token_num(prompt));
                Console.Out.Flush();
                if (!call_gpt) return "";
                var endpoint = "https://api.openai.com/v1/chat/completions";

                var request = (HttpWebRequest)WebRequest.Create(endpoint);
                request.Method = "POST";
                request.Headers["Authorization"] = "Bearer " + apiKey[api_idx];
                request.ContentType = "application/json";

                JObject message = new JObject() {
                    { "role", "user"},
                    { "content", prompt },
                };

                JObject request_obj =  new JObject() { 
                    { "model" , "gpt-3.5-turbo-16k-0613"},
                    { "messages", new JArray() { message } },
                    { "temperature", 0.2 },
                    { "max_tokens", max_tokens },
                    { "top_p", 0.1 },
                    { "frequency_penalty", 0},
                    { "presence_penalty", 0},
                };

                string requestBody = request_obj.ToString();

                Console.WriteLine($"Request to GPT {api_idx}: {apiKey[api_idx]} " + requestBody);
                Console.Out.Flush();

                byte[] byteArray = Encoding.UTF8.GetBytes(requestBody);
                request.ContentLength = byteArray.Length;

                using (Stream dataStream = request.GetRequestStream()) {
                    dataStream.Write(byteArray, 0, byteArray.Length);
                }

                try {
                    using (WebResponse response = request.GetResponse()) {
                        using (Stream responseStream = response.GetResponseStream()) {
                            using (StreamReader reader = new StreamReader(responseStream)) {
                                string responseJson = reader.ReadToEnd();
                                Console.WriteLine(responseJson);
                                Console.Out.Flush();
                                JObject res = JObject.Parse(responseJson);
                                return res["choices"][0]["message"]["content"].ToString();
                            }
                        }
                    }
                } catch (WebException ex) {
                    using (WebResponse response = ex.Response) {
                        using (Stream responseStream = response.GetResponseStream()) {
                            using (StreamReader reader = new StreamReader(responseStream)) {
                                string errorJson = reader.ReadToEnd();
                                Console.WriteLine(errorJson);
                                Console.Out.Flush();
                                return "";
                            }
                        }
                    }
                }
            }
        }


        public class WebSocket {
            public delegate void Receive(string message);
            public event Receive on_receive;

            List<IWebSocketConnection> allSockets = new List<IWebSocketConnection>();
            Thread serverThread = null;
            public string status_info = "服务未开启";
            readonly Form1_Main form = null;
            WebSocketServer server = null;


            public WebSocket(Form1_Main _form = null) {
                form = _form;
            }

            private void refresh_ui() {
                if (form != null) {
                    form.call_refresh();
                }
            }

            public void run(int port) {
                serverThread = new Thread(new ThreadStart(delegate { setup_server(port); }));
                serverThread.Start();
                serverThread.Priority = ThreadPriority.Highest;
            }

            public void stop() {
                status_info = "服务未开启";
                refresh_ui();
                if (server != null) {
                    server.ListenerSocket.Close();
                    server.Dispose();
                    server = null;
                }
                if (serverThread != null) {
                    serverThread.Abort();
                    serverThread = null;
                }
            }

            void setup_server(int port) {
                string address = "127.0.0.1";
                /*
                string name = Dns.GetHostName();
                IPAddress[] ipadrlist = Dns.GetHostAddresses(name);
                foreach (IPAddress ipadr in ipadrlist) {
                    if (ipadr.AddressFamily.Equals(AddressFamily.InterNetwork) && !ipadr.ToString().StartsWith("127.0.0")) {
                        Console.WriteLine(ipadr.ToString());
                        address = ipadr.ToString();
                    }
                }
                */

                FleckLog.Level = LogLevel.Error;

                server = new WebSocketServer("ws://" + address + ":" + port.ToString());
                status_info = "服务已启动，正在等待连接";
                refresh_ui();
                server.Start(socket => {
                    socket.OnOpen = () => {
                        Console.WriteLine("Open!");
                        Console.Out.Flush();
                        allSockets.Add(socket);
                        status_info = "新client已连接";
                        Console.WriteLine("新client已连接");
                        Console.Out.Flush();
                        refresh_ui();
                    };
                    socket.OnClose = () => {
                        Console.WriteLine("Close!");
                        Console.Out.Flush();
                        allSockets.Remove(socket);
                        status_info = "对方连接已断开";
                        Console.WriteLine("对方连接已断开");
                        Console.Out.Flush();
                        refresh_ui();
                    };
                    socket.OnMessage = async message => {
                        if (on_receive != null) {
                            await Task.Run(() => on_receive(message)); 
                        } else {
                            receive(message);
                            allSockets.ToList().ForEach(s => s.Send("Echo: " + message));
                            Console.WriteLine("send", message);
                            Console.Out.Flush();
                        }
                    };


                    /// 接受二进制流
                    socket.OnBinary = async binary => {
                        string message = Encoding.UTF8.GetString(binary);
                        if (on_receive != null) {
                            await Task.Run(() => on_receive(message));
                        } else {
                            receive(message);
                            allSockets.ToList().ForEach(s => s.Send("Echo: " + message));
                            Console.WriteLine("send", message);
                            Console.Out.Flush();
                        }
                    };
                    socket.OnError = error => {
                        Console.WriteLine("Error!");
                        Console.Out.Flush();
                        allSockets.Remove(socket);
                        status_info = "连接出错";
                        refresh_ui();
                    };
                });

            }

            public void receive(string message) {
                Console.WriteLine(message);
                Console.Out.Flush();
                Trace.WriteLine("receive:" + message);
                allSockets.ToList().ForEach(s => s.Send("Echo: " + message));
            }
            public void send(string message) {
                string msg_print = "";
                if (message.Length > 200) {
                    msg_print = message.Substring(0, 200);
                } else {
                    msg_print = message;
                }
                Console.WriteLine("sending to " + allSockets.Count + " clients " + msg_print);
                Console.Out.Flush();
                allSockets.ToList().ForEach(s => {
                    s.Send(message);
                });
            }
        }

    }

}
