using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Diagnostics;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Drawing;
using System.Windows.Forms;
//using System.Windows.Automation;

using System.Threading;
using System.Drawing.Imaging;
using Sunny.UI;
using System.Security.Cryptography;
using UIAutomationClient;

namespace WinEvents {
    enum Operation { Event, Copy, Paste, Save, WindowFocusChange, WindowOpen, WindowClose, Rename, 
                     Click, RightClick, DoubleClick, MiddleClick, TextInput, Enter, FunctionKey, MultiSelect, Drag, Move, Cut, 
                     NewTab, UpdateTab, CloseTab, SwitchTab, SelectText }
    public class OperationList {
        public List<JObject> op_list = null;
        public readonly List<JObject> event_list = null;
        public Thread thread = null;
        public int event_num = -1;
        JsonWriter op_json = null;
        StreamWriter op_sw = null;
        int buffer_len = 100; //每buffer_len个item清空一次
        int safe_len = 50; // 过safe_len个item后前面的不再改动
        Form1_Main form = null;

        //public LoopTask extraction = null;


        // 主线程通信
        public delegate void ThreadCallBackDelegate(int msg);
        //委托声明
        public ThreadCallBackDelegate callback;

        public OperationList(Form1_Main _form, ref List<JObject> _event_list, String _op_file_path) {
            form = _form;
            op_sw = File.CreateText(_op_file_path);
            op_json = new JsonTextWriter(op_sw);
            op_json.Formatting = Formatting.Indented;
            op_list = new List<JObject>();

            event_list = _event_list;
            thread = new Thread(run);
            thread.Start();
        }


        // for  外部调用
        public OperationList(string _event_file_path, string _op_file_path) {
            form = null;
            op_sw = File.CreateText(_op_file_path);
            op_json = new JsonTextWriter(op_sw);
            op_json.Formatting = Formatting.Indented;
            op_list = new List<JObject>();

            // from event path to event list
            JArray jarray = (JArray)Utils.read_json(_event_file_path);
            List<JObject> list = new List<JObject>();
            foreach (JObject obj in jarray) {
                list.Add(obj);
            }

            event_list = list;
            Console.WriteLine("total events: " + list.Count.ToString());
            event_num = list.Count;

            int tail = 0;
            op_json.WriteStartArray();
            while (event_num == -1 || tail < event_num) {
                // check eventlist
                if (event_list.Count > tail) { //
                    if (((JObject)event_list[tail]).ContainsKey("uncomplete") && (int)event_list[tail]["uncomplete"] == 0) {
                        if (event_list[tail]["type"].ToString() == "mouse" || event_list[tail]["type"].ToString() == "mouse_up")
                            new_event(event_list, tail);
                        else if (event_list[tail]["type"].ToString() == "keyboard") {
                            new_event_keyboard(event_list, tail);
                        } else if (event_list[tail]["type"].ToString() == "chrome") {
                            new_event_chrome(event_list, tail);
                        } else {
                            Debug.WriteLine("undefined event type: " + event_list[tail]["type"].ToString());
                        }
                        tail += 1;
                    } else {
                        event_list.Remove(event_list[tail]);
                        event_num -= 1;
                    }
                    
                    //extraction = new LoopTask(Global.List2JArray(op_list), Global.List2JArray(form.ui_list));
                    //int res = extraction.extract_loop_online();
                    //if (callback != null) callback(res);

                    

                }
            }
            //Clear();
            //op_list.WriteTo(op_json);
            //op_json.Flush();
            for (int i = 0; i < op_list.Count; i++) {
                if (op_list[i]["type"].ToString() != Operation.Event.ToString()) {
                    op_list[i].WriteTo(op_json);
                    op_json.Flush();
                }
            }
            op_json.WriteEndArray();
            op_sw.Close();
        }



        public void run() {
            int tail = 0;
            op_json.WriteStartArray();
            while (event_num == -1 || tail < event_num) {
                // check eventlist
                if (event_list.Count > tail && ((JObject)event_list[tail]).ContainsKey("uncomplete") && (int)event_list[tail]["uncomplete"] == 0) {
                    if (event_list[tail]["type"].ToString() == "mouse" || event_list[tail]["type"].ToString() == "mouse_up")
                        new_event(event_list, tail);
                    else if (event_list[tail]["type"].ToString() == "keyboard") {
                        new_event_keyboard(event_list, tail);
                    } else if (event_list[tail]["type"].ToString() == "chrome") {
                        new_event_chrome(event_list, tail);
                    } else {
                        Debug.WriteLine("undefined event type: " + event_list[tail]["type"].ToString());
                    }

                    //extraction = new LoopTask(Global.List2JArray(op_list), Global.List2JArray(form.ui_list));
                    //int res = extraction.extract_loop_online();
                    //if (callback != null) callback(res);

                    tail += 1;


                    //Console.WriteLine(op_list.Count);

                    if (op_list.Count > buffer_len + safe_len) {
                        for (int i = 0; i < buffer_len; i++) {
                            if (op_list[i]["type"].ToString() != Operation.Event.ToString()) {
                                op_list[i].WriteTo(op_json);
                                op_json.Flush();
                            }

                        }
                        List<JObject> rest = new List<JObject>();
                        for (int i = buffer_len; i < op_list.Count; i++) {
                            rest.Add(op_list[i]);
                        }
                        op_list.Clear();
                        op_list = rest;
                    }
                }

                Thread.Sleep(50);

            }
            //op_list.WriteTo(op_json);
            //op_json.Flush();
            for (int i = 0; i < op_list.Count; i++) {
                if (op_list[i]["type"].ToString() != Operation.Event.ToString()) {
                    op_list[i].WriteTo(op_json);
                    op_json.Flush();
                }
            }
            op_json.WriteEndArray();
            op_sw.Close();
        }

        public bool remove_last() {
            op_list.Remove(op_list.Last());
            return true;
        }

        /// <summary>
        /// 根据new opreation的timestamp插入到合适的位置，返回前一个operation
        /// </summary>
        /// <param name="new_op"></param>
        /// <returns></returns>
        public JObject insert(JObject new_op) {
            if (op_list.Count == 0) {
                op_list.Add(new_op);
                return null;
            }

            int i = op_list.Count - 1;
            while (i >= 0 && (long)op_list[i]["timestamp_ms"] >= (long)new_op["timestamp_ms"]) {
                i--;
            }
            if (i + 1 >= 0) {
                op_list.Insert(i + 1, new_op);
                if (i >= 0) {
                    return (JObject)op_list[i];
                } else {
                    return null;
                }

            }

            return null;
        }

        public void new_event(List<JObject> event_list, int tail) {
            if (event_list == null) return;

            JObject current_event = (JObject)event_list[tail];
            if (current_event == null) return;

            JObject last_event = null;
            if (tail > 1)
                last_event = (JObject)event_list[tail - 1];

            JObject op_object = new JObject();
            op_object.Add("src", "win");
            op_object.Add("type", Operation.Event.ToString());
            op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
            op_object.Add("event_index", current_event["event_index"]);
            op_object.Add("data", current_event);


            op_object["data"]["top_window"]["changed"] = "true";
            op_object["data"]["context"]["changed"] = "same";
            if (last_event != null && last_event["type"].ToString() != "chrome") {
                // 判断topwindow是否变化
                if (((JObject)current_event["top_window"]).ContainsKey("handle")
                    && ((JObject)last_event["top_window"]).ContainsKey("handle")
                    && current_event["top_window"]["handle"].ToString() != last_event["top_window"]["handle"].ToString()) {
                    op_object["data"]["top_window"]["changed"] = "true";
                } else {
                    op_object["data"]["top_window"]["changed"] = "false";
                }
                //判断窗口数量是否变化
                if (current_event["context"] is JObject 
                    && ((JObject)current_event["context"]).ContainsKey("windows_cnt")
                    && last_event["context"] is JObject 
                    && ((JObject)last_event["context"]).ContainsKey("windows_cnt")) {
                    int last_cnt = int.Parse(last_event["context"]["windows_cnt"].ToString());
                    int cur_cnt = int.Parse(current_event["context"]["windows_cnt"].ToString());
                    if (last_cnt < cur_cnt)
                        op_object["data"]["context"]["changed"] = "add";
                    else if (last_cnt > cur_cnt)
                        op_object["data"]["context"]["changed"] = "subtract";
                }
            }

            this.insert(op_object);
            check_merge();
            return;
        }


        public static bool IsFunctionalKey(string inputStr) {
            string[] functionalKeys = {
                "Tab", "LControlKey", "LWin", "LMenu", "RMenu", "RControlKey", 
                "RWin", "Escape", //"Delete", "Space", "Back", "Left", "Up", "Down", "Right","RShiftKey","Capital", "LShiftKey",
                "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12" };
            return Array.IndexOf(functionalKeys, inputStr) != -1;
        }

        public void new_event_keyboard(List<JObject> event_list, int tail) {

            if (event_list == null) return;
            JObject current_event = (JObject)event_list[tail];
            if (current_event == null) return;
            JObject last_event = null;
            if (tail > 0)
                last_event = (JObject)event_list[tail - 1];

            
            if (current_event.ContainsKey("top_window")) {
                current_event["top_window"]["changed"] = "true";
            }
            current_event["context"]["changed"] = "same";
            if (last_event != null && last_event["type"].ToString() != "chrome") {
                // 判断topwindow是否变化
                if (((JObject)current_event["top_window"]).ContainsKey("handle")
                    && ((JObject)last_event["top_window"]).ContainsKey("handle")
                    && current_event["top_window"]["handle"].ToString() != last_event["top_window"]["handle"].ToString()) {
                    current_event["top_window"]["changed"] = "true";
                } else {
                    current_event["top_window"]["changed"] = "false";
                }
                //判断窗口数量是否变化
                if (current_event["context"] is JObject
                    && ((JObject)current_event["context"]).ContainsKey("windows_cnt")
                    && last_event["context"] is JObject
                    && ((JObject)last_event["context"]).ContainsKey("windows_cnt")) {
                    int last_cnt = int.Parse(last_event["context"]["windows_cnt"].ToString());
                    int cur_cnt = int.Parse(current_event["context"]["windows_cnt"].ToString());
                    if (last_cnt < cur_cnt)
                        current_event["context"]["changed"] = "add";
                    else if (last_cnt > cur_cnt)
                        current_event["context"]["changed"] = "subtract";
                }
            }

            bool has_functionkey = false;
            List<string> keys = ((JArray)current_event["keys"]).Select(jv => (string)jv).ToList();
            if (!keys.Contains(current_event["keydata"].ToString())) {
                keys.Add(current_event["keydata"].ToString());
            }
            foreach (string key in keys) {
                if (IsFunctionalKey(key)) {
                    has_functionkey = true;
                }
            }

            if (current_event["keydata"].ToString() == "C" && current_event["keys"].ToString().Contains("Control")) {
                // 复制
                JObject op_object = new JObject();
                op_object.Add("src", "win");
                op_object.Add("type", Operation.Copy.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["focused_element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                JObject param = new JObject();
                param.Add("element", current_event["focused_element"]);
                param.Add("text", current_event["focused_element"]["text"]);
                op_object.Add("param", param);
                this.insert(op_object);

            } else if (current_event["keydata"].ToString() == "V" && current_event["keys"].ToString().Contains("Control")) {
                // 粘贴
                JObject op_object = new JObject();
                op_object.Add("src", "win");
                op_object.Add("type", Operation.Paste.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["focused_element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                // 获取粘贴内容
                string paste_data = "";
                JArray clipboard = (JArray)current_event["clipboard"];
                if (clipboard != null && clipboard.Count > 0) {
                    paste_data = clipboard[0].ToString();
                }
                JObject param = new JObject();
                param.Add("element", current_event["focused_element"]);
                param.Add("text", paste_data);
                op_object.Add("param", param);
                this.insert(op_object);
            } else if (current_event["keydata"].ToString() == "S" && current_event["keys"].ToString().Contains("Control")) {
                // 保存
                JObject op_object = new JObject();
                op_object.Add("src", "win");
                op_object.Add("type", Operation.Save.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["focused_element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                op_object.Add("param", new JObject());
                this.insert(op_object);

                // FileSave
                if (true) {
                    if (form != null) { form.file_event_list_add("FileSave", FileController.get_current_filepath()); }
                }


            } else if (current_event["keydata"].ToString() == "Return") {
                // 回车
                JObject op_object = new JObject();
                op_object.Add("src", "win");
                op_object.Add("type", Operation.Enter.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["focused_element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                op_object.Add("param", new JObject());
                this.insert(op_object);
            } else if (has_functionkey) {
                // 功能键
                JObject op_object = new JObject();
                op_object.Add("src", "win");
                op_object.Add("type", Operation.FunctionKey.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["focused_element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                JObject param = new JObject();
                param.Add("keydata", string.Join(" ", keys));
                param.Add("element", current_event["focused_element"]);
                op_object.Add("param", param);
                this.insert(op_object);
            } else {
                // 剩下的都是文本输入，暂时包括Space和back
                JObject op_object = new JObject();
                op_object.Add("src", "win");
                op_object.Add("type", Operation.TextInput.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["focused_element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);

                //操作的参数
                string text = "fake data";
                if (current_event["focused_element"] != null && current_event["focused_element"].ToString() != "" && 
                    ((JObject)current_event["focused_element"]).ContainsKey("text")) {
                    text = current_event["focused_element"]["text"].ToString();
                }
                JObject param = new JObject();
                param.Add("element", current_event["focused_element"]);
                param.Add("text", text);
                param.Add("text_before", text);
                param.Add("text_append", "");
                op_object.Add("param", param);
                this.insert(op_object);
            }
            check_merge();
            return;
        }

        public void new_event_chrome(List<JObject> event_list, int tail) {
            if (event_list == null) return;

            JObject current_event = (JObject)event_list[tail];
            if (current_event == null) return;

            JObject last_event = null;
            if (tail > 1)
                last_event = (JObject)event_list[tail - 1];


            JObject op_object = new JObject();
            op_object.Add("src", "chrome");


            if (current_event["type_from_chrome"].ToString() == "click") {
                op_object.Add("type", Operation.Click.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                op_object.Add("x", current_event["x"]);
                op_object.Add("y", current_event["y"]);
                JObject param = new JObject();
                param.Add("element_chrome", current_event["element"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "dblclick") {
                op_object.Add("type", Operation.DoubleClick.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                op_object.Add("x", current_event["x"]);
                op_object.Add("y", current_event["y"]);
                JObject param = new JObject();
                param.Add("element_chrome", current_event["element"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "input") {
                op_object.Add("type", Operation.TextInput.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                JObject param = new JObject();
                param.Add("element_chrome", current_event["element"]);
                param.Add("text", current_event["data"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "copy") {
                op_object.Add("type", Operation.Copy.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                JObject param = new JObject();
                param.Add("element_chrome", current_event["element"]);
                param.Add("text", current_event["data"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "paste") {
                op_object.Add("type", Operation.Paste.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                JObject param = new JObject();
                param.Add("element_chrome", current_event["element"]);
                param.Add("text", current_event["data"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "cut") {
                op_object.Add("type", Operation.Cut.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                JObject param = new JObject();
                param.Add("element_chrome", current_event["element"]);
                param.Add("text", current_event["data"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "drop") { //todo: drop事件暂时作为drag事件来处理
                op_object.Add("type", Operation.Drag.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                JObject param = new JObject();
                param.Add("element_chrome", current_event["element"]);
                param.Add("text", current_event["data"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "enter") {
                op_object.Add("type", Operation.Enter.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                op_object.Add("param", new JObject());

            } else if (current_event["type_from_chrome"].ToString() == "newTab") {
                op_object.Add("type", Operation.NewTab.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                JObject param = new JObject();
                param.Add("url", current_event["tab_url"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "updateTab") {
                op_object.Add("type", Operation.UpdateTab.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                JObject param = new JObject();
                param.Add("url", current_event["tab_url"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "closeTab") {
                // 暂不记录closeTab
                /*
                op_object.Add("type", Operation.CloseTab.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                JObject param = new JObject();
                op_object.Add("param", param);
                */
                return;
            } else if (current_event["type_from_chrome"].ToString() == "switchTab") {
                op_object.Add("type", Operation.SwitchTab.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                JObject param = new JObject();
                param.Add("url", current_event["tab_url"]);
                op_object.Add("param", param);
            } else if (current_event["type_from_chrome"].ToString() == "selectText") {
                op_object.Add("type", Operation.SelectText.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                JObject param = new JObject();
                param.Add("element_chrome", current_event["element"]);
                param.Add("text", current_event["text"]);
                op_object.Add("param", param);
            }

            // 增加top_window记录方便找uitree时判断是chrome类型
            JObject top_window_chrome = new JObject {
                { "process_name", "Chrome" }
            };
            if (current_event.ContainsKey("top_tab")) {
                top_window_chrome.Add("top_tab", current_event["top_tab"]);
            }
            op_object.Add("top_window", top_window_chrome);
            op_object.Add("context", (JArray)current_event["context"]);
            this.insert(op_object);
            int index = op_list.IndexOf(op_object);


            /// merge for chrome events only
            JObject last_op = null;
            if (index > 0) last_op = op_list[index - 1];
            JObject last_op_2 = null;
            if (index > 1) last_op_2 = op_list[index - 2];


            // 合并SelectText
            if (op_object["type"].ToString() == Operation.SelectText.ToString() &&
                last_op != null &&
                last_op["src"].ToString() == "chrome" &&
                last_op["type"].ToString() == Operation.SelectText.ToString()) {
                op_list.Remove(last_op);
            }

            /// 如果是doubleclick，去掉前一个click（click已经被merge了）
            if (op_object["type"].ToString() == Operation.DoubleClick.ToString() &&
                last_op != null && 
                last_op["src"].ToString() == "chrome" &&
                last_op["type"].ToString() == Operation.Click.ToString()) {
                op_list.Remove(last_op); 
                if (last_op_2 != null && 
                    last_op_2["src"].ToString() == "chrome" &&
                    last_op_2["type"].ToString() == Operation.Click.ToString()) {
                    op_list.Remove(last_op_2);
                }
            }


            /// 如果前一个是click，内容有复制，去掉当前copy
            if (op_object["type"].ToString() == Operation.Copy.ToString() &&
                last_op != null && 
                last_op["src"].ToString() == "chrome" &&
                last_op["type"].ToString() == Operation.Click.ToString() &&
                (last_op["element"]["text"].ToString().Contains("复制") || last_op["element"]["text"].ToString().ToLower().Contains("copy")||
                (((JObject)last_op["element"]).ContainsKey("class") && last_op["element"]["class"].ToString().ToLower().Contains("copy")))) {
                op_list.Remove(op_object);
                last_op.Add("operation", Operation.Copy.ToString());
            }

            /*
            /// 合并element参数相同的相同操作
            if (last_op != null && 
                op_object["type"].ToString() == last_op["type"].ToString() &&
                op_object.ContainsKey("param") && ((JObject)op_object["param"]).ContainsKey("element_chrome") &&
                last_op.ContainsKey("param") && ((JObject)last_op["param"]).ContainsKey("element_chrome") &&
                UITree.equals((JObject)op_object["param"]["element_chrome"], (JObject)last_op["param"]["element_chrome"])) {
                op_list.Remove(last_op);
            }
            */

            check_merge();
            return;
        }


        /// <summary>
        /// 检查一下有没有可以merge成operation的event
        /// </summary>
        /// <returns></returns>
        private bool check_merge() {
            JObject current_op = op_list.Last();
            if (current_op == null) return true;

            JObject last_op_1 = null;
            if (op_list.Count > 1)
                last_op_1 = op_list[op_list.Count - 2];

            JObject last_op_2 = null;
            if (op_list.Count > 2)
                last_op_2 = op_list[op_list.Count - 3];

            /// (to be deleted) WindowFocusChange
            /*
            /// chrome：切换到别的页面，增加WindowFocusChange
            if ((current_op["src"].ToString() == "win") &&
                last_op_1 != null && last_op_1["src"].ToString() == "chrome") {
                JObject new_op = new JObject();
                new_op.Add("src", "win");
                new_op.Add("type", Operation.WindowFocusChange.ToString());
                new_op.Add("timestamp_ms", (long)current_op["timestamp_ms"] - 1);
                new_op.Add("event_index", current_op["event_index"]);

                IUIAutomationElement top_window = null;
                JObject top_window_info = UIController.get_top_window(ref top_window);
                JObject param = new JObject();
                param.Add("window", top_window_info);
                new_op.Add("param", param);

                this.insert(new_op);
            }
            */

            /*
            /// 判断focuschange（鼠标事件记录的）
            if (current_op["type"].ToString() == Operation.Event.ToString()
                && current_op["data"]["context"] != null
                && last_op_1 != null) {

                if (//current_op["data"]["top_window"]["changed"].ToString() == "true"
                    //&& current_op["data"]["context"]["changed"].ToString() == "false"
                    last_op_1["type"].ToString() != Operation.WindowFocusChange.ToString()) {
                    //特判：点击任务栏，直接删除
                    if (last_op_1["type"].ToString() == Operation.Click.ToString() && ((JArray)last_op_1["element"]["autoids"]).Count > 1
                        && last_op_1["element"]["autoids"][1]["classname"].ToString() == "MSTaskListWClass"
                        && last_op_1["element"]["autoids"][1]["control_type"].ToString() == "ToolBar") {
                        op_list.Remove(last_op_1);
                        last_op_1 = null;
                    }
                }
            }
            */
            /*
            /// 判断focuschange（键盘事件记录的）
            if (current_op["type"].ToString() != Operation.Event.ToString() && current_op["type"].ToString() != Operation.WindowFocusChange.ToString() && (!current_op.ContainsKey("src") || current_op["src"].ToString() != "chrome")) { //todo:去掉reserved
                if (current_op["top_window"].ToString() != "" && current_op["top_window"]["changed"].ToString() == "true" && current_op["context"]["changed"].ToString() == "false") {
                    if (last_op_1["type"].ToString() == Operation.Event.ToString()) {
                        JObject op_object = new JObject();
                        op_object.Add("src", "win");
                        op_object.Add("type", Operation.WindowFocusChange.ToString());
                        op_object.Add("timestamp_ms", last_op_1["timestamp_ms"]);
                        op_object.Add("event_index", last_op_1["event_index"]);
                        if (last_op_1["data"]["element"] != null && last_op_1["data"]["element"]["path"] != null && last_op_1["data"]["element"]["path"].ToString() == "Desktop")
                            op_object.Add("data", "Desktop");   //桌面特殊记录
                        else
                            op_object.Add("data", current_op["top_window"]["autoids"]);   //data记录切换后的窗口的autoid
                        op_object.Add("element", last_op_1["data"]["element"]);
                        op_object.Add("top_window", last_op_1["data"]["top_window"]);
                        if (op_object["data"]["top_window"] != null && ((JObject)op_object["data"]["top_window"]).ContainsKey("changed"))
                            op_object["data"]["top_window"]["changed"] = "false";
                        op_object.Add("context", last_op_1["data"]["context"]);
                        op_object.Add("focused_element", last_op_1["data"]["focused_element"]);
                        if (((JObject)last_op_1["data"]).ContainsKey("x"))
                            op_object.Add("x", last_op_1["data"]["x"]);
                        if (((JObject)last_op_1["data"]).ContainsKey("y"))
                            op_object.Add("y", last_op_1["data"]["y"]);
                        //操作的参数
                        JObject param = new JObject();
                        param.Add("window", current_op["top_window"]);
                        op_object.Add("param", param);
                        this.insert(op_object);
                    } else {
                        JObject op_object = new JObject();
                        op_object.Add("src", "win");
                        op_object.Add("type", Operation.WindowFocusChange.ToString());
                        op_object.Add("timestamp_ms", last_op_1["timestamp_ms"]);
                        op_object.Add("event_index", last_op_1["event_index"]);
                        if (last_op_1["element"] != null && last_op_1["element"]["path"] != null && last_op_1["element"]["path"].ToString() == "Desktop")
                            op_object.Add("data", "Desktop");   //桌面特殊记录
                        else
                            op_object.Add("data", current_op["top_window"]["autoids"]);   //data记录切换后的窗口的autoid
                        op_object.Add("element", last_op_1["element"]);
                        op_object.Add("top_window", last_op_1["top_window"]);
                        op_object["top_window"]["changed"] = "false";
                        op_object.Add("context", last_op_1["context"]);
                        op_object.Add("focused_element", last_op_1["focused_element"]);
                        if (((JObject)last_op_1).ContainsKey("x"))
                            op_object.Add("x", last_op_1["x"]);
                        if (((JObject)last_op_1).ContainsKey("y"))
                            op_object.Add("y", last_op_1["y"]);
                        //操作的参数
                        JObject param = new JObject();
                        param.Add("window", current_op["top_window"]);
                        op_object.Add("param", param);
                        this.insert(op_object);
                    }

                }
            }

            */
            /*
            ///合并alt-tab
            if (last_op_1 != null && last_op_1["type"].ToString() == Operation.FunctionKey.ToString() && last_op_1["keydata"].ToString() == "Tab"
                && !(current_op["type"].ToString() == Operation.FunctionKey.ToString() && current_op["keydata"].ToString() == "Tab")) {
                //判断当前不是tab,上一次是tab
                //如果前面有连续的tab，删掉前面操作的focuschange
                int del_count = 0;//需要删除的操作个数
                for (int i = op_list.Count() - 3; i >= 0; i--) {
                    JObject this_event = (JObject)op_list[i];
                    //跳过所有tab和focuschange
                    if (this_event != null && this_event["type"].ToString() == Operation.FunctionKey.ToString() && this_event["keydata"].ToString() == "Tab") {
                        del_count++;
                        continue;
                    }
                    if (this_event != null && this_event["type"].ToString() == Operation.WindowFocusChange.ToString()) {
                        del_count++;
                        continue;
                    }
                    //找到了alt,比较两次topwindow不同,则插入focuschange
                    if (this_event != null && this_event["type"].ToString() == Operation.FunctionKey.ToString() && this_event["keydata"].ToString() == "LMenu"
                        && this_event["top_window"] != null && this_event["top_window"]["autoids"] != null) {
                        del_count++;
                        if (current_op["type"].ToString() != Operation.Event.ToString()) {
                            if (current_op["top_window"] != null && current_op["top_window"]["autoids"] != null && this_event["top_window"]["autoids"] != current_op["top_window"]["autoids"]) {
                                JObject op_object = new JObject();
                                op_object.Add("type", Operation.WindowFocusChange.ToString());
                                op_object.Add("timestamp_ms", this_event["timestamp_ms"]);
                                op_object.Add("event_index", this_event["event_index"]);
                                op_object.Add("data", current_op["top_window"]["autoids"]);     //切换后的窗口
                                op_object.Add("top_window", this_event["top_window"]);  //切换前的窗口
                                op_object.Add("context", this_event["context"]);
                                if (((JObject)this_event).ContainsKey("x"))
                                    op_object.Add("x", this_event["x"]);
                                if (((JObject)this_event).ContainsKey("y"))
                                    op_object.Add("y", this_event["y"]);
                                //操作的参数
                                JObject param = new JObject();
                                param.Add("window", current_op["top_window"]);
                                op_object.Add("param", param);
                                this.insert(op_object);
                                //删除之前alt、所有tab和focuschange
                                for (int j = 0; j < del_count + 1; j++) {
                                    op_list.Remove((JObject)op_list[i]);
                                }
                                op_list.Remove(last_op_1);
                            }
                        } else {
                            if (current_op["data"]["top_window"] != null && current_op["data"]["top_window"]["autoids"] != null && this_event["top_window"]["autoids"] != current_op["data"]["top_window"]["autoids"]) {
                                JObject op_object = new JObject();
                                op_object.Add("type", Operation.WindowFocusChange.ToString());
                                op_object.Add("timestamp_ms", this_event["timestamp_ms"]);
                                op_object.Add("event_index", this_event["event_index"]);
                                op_object.Add("data", current_op["data"]["top_window"]["autoids"]);     //切换后的窗口
                                op_object.Add("top_window", this_event["top_window"]);  //切换前的窗口
                                op_object.Add("context", this_event["context"]);
                                if (((JObject)this_event).ContainsKey("x"))
                                    op_object.Add("x", this_event["x"]);
                                if (((JObject)this_event).ContainsKey("y"))
                                    op_object.Add("y", this_event["y"]);
                                //操作的参数
                                JObject param = new JObject();
                                param.Add("window", current_op["data"]["top_window"]);
                                op_object.Add("param", param);
                                this.insert(op_object);
                                //删除之前alt、所有tab和focuschange
                                for (int j = 0; j < del_count + 1; j++) {
                                    op_list.Remove((JObject)op_list[i]);
                                }
                                op_list.Remove(last_op_1);
                            }
                        }
                    }
                }
            }


            */









            /// 0. 对上一个操作处理
            /// 当窗口增加+倒数第二个操作是双击时，判断为WindowOpen
            if (last_op_1 != null && last_op_1["type"].ToString() == Operation.DoubleClick.ToString()) {
                if (current_op["type"].ToString() == Operation.Event.ToString()) {
                    if (current_op["data"]["context"]["changed"].ToString() == "add") {
                        last_op_1["type"] = Operation.WindowOpen.ToString();
                    }
                } else if (current_op["src"].ToString() != "chrome" && current_op["context"]["changed"].ToString() == "add") {
                    last_op_1["type"] = Operation.WindowOpen.ToString();
                }
            }


            /// 1. 前置处理，修复记录问题包括TextInput和等待加载问题

            // 对excel 点击两次的特殊处理：把param element（编辑项目）替换成上一个操作的element
            if (current_op["type"].ToString() == Operation.TextInput.ToString()
                && current_op["src"].ToString() == "win" 
                && current_op["param"].ToString() != "" 
                && ((JObject)current_op["param"]).ContainsKey("element") 
                && current_op["param"]["element"].ToString() != "" 
                && ((JObject)current_op["param"]["element"]).ContainsKey("autoids")
                && current_op["param"]["element"]["autoids"].ToString() != null 
                && ((JArray)current_op["param"]["element"]["autoids"]).Count() > 0 
                && current_op["param"]["element"]["autoids"][0]["classname"].ToString() == "EXCEL6" 
                && last_op_1 != null
                && last_op_1.ContainsKey("element")
                && last_op_1["element"].ToString() != ""
                && ((JObject)last_op_1["element"]).ContainsKey("autoids")
                && last_op_1["element"]["autoids"].ToString() != null 
                && ((JArray)last_op_1["element"]["autoids"]).Count() > 0 
                && last_op_1["element"]["autoids"][0]["classname"].ToString() != "EXCEL6") {

                current_op["param"]["element"] = last_op_1["element"].DeepClone();
            }


            /// 补充上一个TextInput的内容、上上个TextInput的内容
            if (last_op_1 != null 
                && last_op_1["type"].ToString() == Operation.TextInput.ToString()
                && last_op_1["src"].ToString() == "win"
                && current_op["type"].ToString() != Operation.TextInput.ToString()) {

                JObject focused_element;
                if (current_op["type"].ToString() == Operation.Event.ToString()) {
                    focused_element = (JObject)current_op["data"]["focused_element"];
                } else {
                    focused_element = (JObject)current_op["focused_element"];
                }

                if (focused_element.ContainsKey("text") && focused_element["text"].ToString() != "") {
                    last_op_1["param"]["text"] = focused_element["text"];
                    last_op_1["param"]["text_append"] = get_text_append(last_op_1["param"]["text_before"].ToString(), last_op_1["param"]["text"].ToString());
                }
            }

            if (last_op_2 != null && last_op_2["type"].ToString() == Operation.TextInput.ToString() 
                && last_op_2["src"].ToString() == "win"
                && last_op_1["type"].ToString() == Operation.Enter.ToString() 
                && current_op["type"].ToString() != Operation.TextInput.ToString()) {
                // 检查focused element是否变了
                JObject focused_element;
                if (current_op["type"].ToString() == Operation.Event.ToString()) {
                    focused_element = (JObject)current_op["data"]["focused_element"];
                } else {
                    focused_element = (JObject)current_op["focused_element"];
                }
                // 如果没变（当前的focused element和textinput的param element一样），则补充Textinput的内容
                if (((JObject)last_op_2["param"]).ContainsKey("element") &&
                    focused_element != null &&
                    focused_element.ContainsKey("autoids") && ((JObject)last_op_2["param"]["element"]).ContainsKey("autoids") &&
                    focused_element["autoids"].ToString() == last_op_2["param"]["element"]["autoids"].ToString() &&
                    focused_element.ContainsKey("text") && focused_element["text"].ToString() != "") {
                    last_op_2["param"]["text"] = focused_element["text"];
                    last_op_2["param"]["text_append"] = get_text_append(last_op_2["param"]["text_before"].ToString(), last_op_2["param"]["text"].ToString());
                }

                // 对excel特殊处理1（当前的focused element和textinput的focused element一样）
                if (last_op_2.ContainsKey("focused_element") && last_op_2["focused_element"].ToString() != "" &&
                    focused_element != null &&
                    focused_element.ContainsKey("autoids") && ((JObject)last_op_2["focused_element"]).ContainsKey("autoids") &&
                    focused_element["autoids"].ToString() == last_op_2["focused_element"]["autoids"].ToString() &&
                    focused_element.ContainsKey("text") && focused_element["text"].ToString() != "") {
                    last_op_2["param"]["text"] = focused_element["text"];
                    last_op_2["param"]["text_append"] = get_text_append(last_op_2["param"]["text_before"].ToString(), last_op_2["param"]["text"].ToString());
                }

               
                // 对excel特殊处理2（当前focused element和上一个enter的focused element一样
                if (focused_element != null && focused_element.ContainsKey("autoids") &&
                    focused_element["autoids"].ToString() != null && ((JArray)focused_element["autoids"]).Count() > 0 &&
                    focused_element["autoids"][0]["classname"].ToString() == "EXCEL6" &&
                    focused_element["text"].ToString() != "") 
                {
                    last_op_2["param"]["text"] = focused_element["text"];
                    last_op_2["param"]["text_append"] = get_text_append(last_op_2["param"]["text_before"].ToString(), last_op_2["param"]["text"].ToString());
                }
            }

            /// 修复上一个param里element为等待加载的情况（替换成当前event的focused_element）
            if (last_op_1 != null
                && last_op_1.ContainsKey("param") 
                && last_op_1["param"].ToString() != "" 
                && ((JObject)last_op_1["param"]).ContainsKey("element") 
                && last_op_1["param"]["element"] != null
                && last_op_1["param"]["element"].ToString() != ""
                && ((JObject)last_op_1["param"]["element"]).ContainsKey("autoids")
                && last_op_1["param"]["element"]["autoids"].Count() > 0 
                && (last_op_1["param"]["element"]["autoids"][0]["autoid"].ToString() == "ThreadWaitDialogWindow" 
                    || last_op_1["param"]["element"]["autoids"][0]["autoid"].ToString() == "ThreadedWaitDialogWindow")
                && current_op.ContainsKey("data")
                && current_op["data"].ToString() != ""
                && ((JObject)current_op["data"]).ContainsKey("focused_element"))
            {
                last_op_1["param"]["element"] = current_op["data"]["focused_element"];
            }


            /// 1. keyboard merge TextInput
            /// 包括 TextInput-TextInput和TextInput-Enter-TextInput（两个element一样）
            if (last_op_1 != null
                && current_op["src"].ToString() == last_op_1["src"].ToString()
                && current_op["type"].ToString() == Operation.TextInput.ToString()
                && last_op_1["type"].ToString() == Operation.TextInput.ToString()) {

                current_op["element"] = last_op_1["element"];
                //current_op["param"]["element"] = last_op_1["param"]["element"];
                current_op["param"]["text_before"] = last_op_1["param"]["text_before"];
                op_list.Remove(last_op_1);

                return true;
            }

            if (last_op_1 != null && last_op_2 != null
                && current_op["src"].ToString() == last_op_1["src"].ToString()
                && current_op["src"].ToString() == last_op_2["src"].ToString()
                && current_op["type"].ToString() == Operation.TextInput.ToString()
                && last_op_1["type"].ToString() == Operation.Enter.ToString()
                && last_op_2["type"].ToString() == Operation.TextInput.ToString()
                && compare_element((JObject)current_op["element"], (JObject)last_op_2["element"])) {

                current_op["element"] = last_op_2["element"];
                //current_op["param"]["element"] = last_op_1["param"]["element"];
                current_op["param"]["text_before"] = last_op_2["param"]["text_before"];
                
                op_list.Remove(last_op_1);
                op_list.Remove(last_op_2);

                return true;
            }

            // 合并functionkey // todo: 连续两个functionkey的情况
            if (last_op_1 != null
                && current_op["src"].ToString() == last_op_1["src"].ToString()
                && current_op["type"].ToString() == Operation.FunctionKey.ToString()
                && last_op_1["type"].ToString() == Operation.FunctionKey.ToString()) {

                op_list.Remove(last_op_1);

                return true;
            }

            /// 2. mouse判断Copy
            if (current_op["type"].ToString() == Operation.Event.ToString()
                && ((JObject)current_op["data"]["element"]).HasValues
                && (current_op["data"]["element"]["text"].ToString().Contains("复制") || current_op["data"]["element"]["text"].ToString().Contains("Copy"))
                && last_op_1 != null 
                && last_op_1["type"].ToString() == Operation.RightClick.ToString()) {

                JObject op_object = new JObject();
                op_object.Add("src", "win");
                op_object.Add("type", Operation.Copy.ToString());
                op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                op_object.Add("event_index", current_op["event_index"]);
                op_object.Add("element", last_op_1["focused_element"]);
                op_object.Add("focused_element", current_op["data"]["focused_element"]);
                op_object.Add("top_window", current_op["data"]["top_window"]);
                op_object.Add("context", current_op["data"]["context"]);
                if(((JObject)current_op["data"]).ContainsKey("x"))
                    op_object.Add("x", current_op["data"]["x"]);
                if(((JObject)current_op["data"]).ContainsKey("y"))
                    op_object.Add("y", current_op["data"]["y"]);
                //操作的参数
                JObject param = new JObject();
                param.Add("element", last_op_1["focused_element"]);
                param.Add("text", last_op_1["focused_element"]["text"]);
                op_object.Add("param", param);

                /// 且删除前两次操作
                op_list.Remove(current_op);
                op_list.Remove(last_op_1);
                this.insert(op_object);
                return true;
            }

            /// 3. mouse判断Paste
            if (current_op["type"].ToString() == Operation.Event.ToString()
                && ((JObject)current_op["data"]["element"]).HasValues
                && (current_op["data"]["element"]["text"].ToString().Contains("粘贴") || current_op["data"]["element"]["text"].ToString().Contains("Paste"))
                && last_op_1 != null 
                && last_op_1["type"].ToString() == Operation.RightClick.ToString()) {

                JObject op_object = new JObject();
                op_object.Add("src", "win");
                op_object.Add("type", Operation.Paste.ToString());
                op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                op_object.Add("event_index", current_op["event_index"]);
                op_object.Add("element", last_op_1["focused_element"]);
                op_object.Add("focused_element", current_op["data"]["focused_element"]);
                op_object.Add("top_window", current_op["data"]["top_window"]);
                op_object.Add("context", current_op["data"]["context"]);
                if(((JObject)current_op["data"]).ContainsKey("x"))
                    op_object.Add("x", current_op["data"]["x"]);
                if(((JObject)current_op["data"]).ContainsKey("y"))
                    op_object.Add("y", current_op["data"]["y"]);
                //操作的参数
                string paste_data = "";
                JArray clipboard = (JArray)last_op_1["clipboard"];
                if (clipboard != null && clipboard.Count > 0) {
                    paste_data = clipboard[0].ToString();
                }
                JObject param = new JObject();
                param.Add("element", last_op_1["focused_element"]);
                param.Add("text", paste_data);
                op_object.Add("param", param);

                /// 且删除前两次操作
                op_list.Remove(current_op);
                op_list.Remove(last_op_1);
                this.insert(op_object);
                return true;
            }

            /// 4. mouse判断left click & double click & windowclose
            if (current_op["type"].ToString() == Operation.Event.ToString()
                && current_op["data"]["type"].ToString() == "mouse"
                && current_op["data"]["button"].ToString() == "Left") {
                /// 单击
                if (current_op["data"]["clicks"].ToString() == "1") {
                    if (((JObject)current_op["data"]["element"]).HasValues
                        && ((JObject)current_op["data"]["element"]).ContainsKey("autoids")
                        && ((JArray)current_op["data"]["element"]["autoids"]).Count > 0
                        && (current_op["data"]["element"]["autoids"][0]["name"].ToString().Contains("关闭")
                            || current_op["data"]["element"]["autoids"][0]["name"].ToString().Contains("Close"))) {
                        /// WindowClose
                        JObject op_object = new JObject();
                        op_object.Add("src", "win");
                        op_object.Add("type", Operation.WindowClose.ToString());
                        op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                        op_object.Add("event_index", current_op["event_index"]);
                        op_object.Add("element", current_op["data"]["element"]);
                        op_object.Add("focused_element", current_op["data"]["focused_element"]);
                        op_object.Add("top_window", current_op["data"]["top_window"]);
                        op_object.Add("context", current_op["data"]["context"]);
                        if (((JObject)current_op["data"]).ContainsKey("x"))
                            op_object.Add("x", current_op["data"]["x"]);
                        if (((JObject)current_op["data"]).ContainsKey("y"))
                            op_object.Add("y", current_op["data"]["y"]);
                        JObject param = new JObject();
                        param.Add("element", current_op["data"]["element"]);
                        op_object.Add("param", param);
                        //op_object.Add("operation", Operation.WindowClose.ToString());

                        op_list.Remove(current_op);
                        this.insert(op_object);


                        // FileClose
                        //if (true) {
                        //    Console.WriteLine("FileClose", FileController.get_current_filepath());
                        //}

                        return true;
                    } else if (((JObject)current_op["data"]["element"]).HasValues
                        && ((JObject)current_op["data"]["element"]).ContainsKey("autoids")
                        && ((JArray)current_op["data"]["element"]["autoids"]).Count > 0
                        && (current_op["data"]["element"]["autoids"][0]["name"].ToString().Contains("保存")
                            || current_op["data"]["element"]["autoids"][0]["name"].ToString().Contains("Save"))) {
                        
                        // FileSave
                        if (true) {
                            if (form != null) { form.file_event_list_add("FileSave", FileController.get_current_filepath()); }

                        }

                    } else if (((JObject)current_op["data"]["element"]).HasValues
                        && ((JObject)current_op["data"]["element"]).ContainsKey("autoids")
                        && ((JArray)current_op["data"]["element"]["autoids"]).Count > 1
                        && current_op["data"]["element"]["autoids"][1]["classname"].ToString() == "MSTaskListWClass"
                        && current_op["data"]["element"]["autoids"][1]["control_type"].ToString() == "ToolBar") {
                        /// 点击任务栏，原本是WindowFoChange，现在删除
                        op_list.Remove(current_op);
                        return true;
                    } else {
                        /// Left Click
                        JObject op_object = new JObject();
                        op_object.Add("src", "win");
                        op_object.Add("type", Operation.Click.ToString());
                        op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                        op_object.Add("event_index", current_op["event_index"]);
                        op_object.Add("element", current_op["data"]["element"]);
                        op_object.Add("focused_element", current_op["data"]["focused_element"]);
                        op_object.Add("top_window", current_op["data"]["top_window"]);
                        op_object.Add("context", current_op["data"]["context"]);
                        if (((JObject)current_op["data"]).ContainsKey("x"))
                            op_object.Add("x", current_op["data"]["x"]);
                        if (((JObject)current_op["data"]).ContainsKey("y"))
                            op_object.Add("y", current_op["data"]["y"]);
                        JObject param = new JObject();
                        param.Add("element", current_op["data"]["element"]);
                        op_object.Add("param", param);

                        op_list.Remove(current_op);
                        this.insert(op_object);
                        return true;
                    }

                } else if (current_op["data"]["clicks"].ToString() == "2"
                           && last_op_1 != null
                           && last_op_1["type"].ToString() == Operation.Click.ToString()) {
                    /// Double Click
                    JObject op_object = new JObject();
                    op_object.Add("src", "win");
                    op_object.Add("type", Operation.DoubleClick.ToString());
                    op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                    op_object.Add("event_index", last_op_1["event_index"]);
                    op_object.Add("focused_element", current_op["data"]["focused_element"]);
                    op_object.Add("element", current_op["data"]["element"]);
                    op_object.Add("top_window", current_op["data"]["top_window"]);
                    op_object.Add("context", current_op["data"]["context"]);
                    if (((JObject)current_op["data"]).ContainsKey("operation"))
                        op_object.Add("operation", current_op["data"]["operation"]);
                    if (((JObject)current_op["data"]).ContainsKey("x"))
                        op_object.Add("x", current_op["data"]["x"]);
                    if (((JObject)current_op["data"]).ContainsKey("y"))
                        op_object.Add("y", current_op["data"]["y"]);
                    //操作的参数
                    JObject param = new JObject();
                    param.Add("element", current_op["data"]["element"]);
                    op_object.Add("param", param);

                    op_list.Remove(current_op);
                    op_list.Remove(last_op_1);
                    this.insert(op_object);




                    // FileOpen
                    //if (op_object["top_window"]["process_name"].ToString() == "explorer") {
                    //    Console.WriteLine("FileOpen", path);
                    //}


                    return true;
                }
            }

            /// 5. mouse判断RightClick
            if (current_op["type"].ToString() == Operation.Event.ToString()
                && current_op["data"]["type"].ToString() == "mouse"
                && current_op["data"]["button"].ToString() == "Right") {
                JObject op_object = new JObject();
                op_object.Add("src", "win");
                op_object.Add("type", Operation.RightClick.ToString());
                op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                op_object.Add("event_index", current_op["event_index"]);
                op_object.Add("element", current_op["data"]["element"]);
                op_object.Add("focused_element", current_op["data"]["focused_element"]);
                op_object.Add("top_window", current_op["data"]["top_window"]);
                op_object.Add("context", current_op["data"]["context"]);
                if (((JObject)current_op["data"]).ContainsKey("x"))
                    op_object.Add("x", current_op["data"]["x"]);
                if (((JObject)current_op["data"]).ContainsKey("y"))
                    op_object.Add("y", current_op["data"]["y"]);
                JObject param = new JObject();
                param.Add("element", current_op["data"]["element"]);
                op_object.Add("param", param);

                op_list.Remove(current_op);
                this.insert(op_object);
                return true;
            }

            /// 6. mouse 根据鼠标抬起判断多选MultiSelect和Drag
            if (current_op["type"].ToString() == Operation.Event.ToString()
                && current_op["data"]["type"].ToString() == "mouse_up"
                && current_op["data"]["button"].ToString() == "Left"
                && last_op_1["type"].ToString() == Operation.Click.ToString()) {

                JObject op_object = new JObject();
                op_object.Add("src", "win");

                JObject from_element = (JObject)last_op_1["element"];
                JObject to_element = (JObject)current_op["data"]["element"];
                string text = null;
                if (compare_element(from_element, to_element)) {
                    // drag 和 drop的元素是同一个，则为拖拽
                    if (to_element.ContainsKey("autoids")
                    && to_element["autoids"].Count() > 0
                    && to_element["autoids"][0]["control_type"].ToString() == "TextRange") {
                        // 如果对象是word里的textrange，则为选择文本
                        op_object.Add("type", Operation.SelectText.ToString());
                        text = to_element["text"].ToString();
                    } else {
                        op_object.Add("type", Operation.Drag.ToString());
                    }
                    
                } else if (((JObject)current_op["data"]["top_window"]).ContainsKey("process_name")
                    && current_op["data"]["top_window"]["process_name"].ToString() == "explorer") {
                    // 文件夹内
                    if (to_element.ContainsKey("autoids")
                        && to_element["autoids"].Count() > 1
                        && to_element["autoids"][0]["classname"].ToString() == "UIItemsView") {
                        op_object.Add("type", Operation.Drag.ToString());
                    } else {
                        // 文件移动
                        op_object.Add("type", Operation.Move.ToString());
                    }
                } else { //其它窗口
                    if (to_element.ContainsKey("autoids")
                    && to_element["autoids"].Count() > 1
                    && to_element["autoids"][1]["autoid"].ToString() == "Grid") {
                        op_object.Add("type", Operation.MultiSelect.ToString());
                    } else {
                        op_object.Add("type", Operation.Drag.ToString());
                    }
                }
                
                op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                op_object.Add("event_index", current_op["event_index"]);
                op_object.Add("element", (JObject)current_op["data"]["element"]);
                op_object.Add("focused_element", current_op["data"]["focused_element"]);
                op_object.Add("top_window", current_op["data"]["top_window"]);
                op_object.Add("context", current_op["data"]["context"]);
                if (((JObject)current_op["data"]).ContainsKey("x")) {
                    op_object.Add("x", current_op["data"]["x"]);
                }
                if (((JObject)current_op["data"]).ContainsKey("y")) {
                    op_object.Add("y", current_op["data"]["y"]);
                }
                    
                //操作的参数
                JObject param = new JObject();
                param.Add("from_element", last_op_1["element"]);
                param.Add("to_element", current_op["data"]["element"]);
                if (((JObject)current_op["data"]).ContainsKey("x")
                    && last_op_1.ContainsKey("x")) {
                    param.Add("to_x", current_op["data"]["x"]);
                    param.Add("to_y", current_op["data"]["y"]);
                    param.Add("from_x", last_op_1["x"]);
                    param.Add("from_y", last_op_1["y"]);
                }
                if (text != null) {
                    param.Add("text", text);
                }
                op_object.Add("param", param);
                op_list.Remove(current_op);
                op_list.Remove(last_op_1);
                this.insert(op_object);
                return true;
            }

            /// 7.mouse判断MiddleClick
            if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" &&
                current_op["data"]["button"].ToString() == "Middle") {
                JObject op_object = new JObject();
                op_object.Add("src", "win");
                op_object.Add("type", Operation.MiddleClick.ToString());
                op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                op_object.Add("event_index", current_op["event_index"]);
                op_object.Add("element", current_op["data"]["element"]);
                op_object.Add("top_window", current_op["data"]["top_window"]);
                op_object.Add("context", current_op["data"]["context"]);
                op_object.Add("focused_element", current_op["data"]["focused_element"]);
                if (((JObject)current_op["data"]).ContainsKey("x"))
                    op_object.Add("x", current_op["data"]["x"]);
                if (((JObject)current_op["data"]).ContainsKey("y"))
                    op_object.Add("y", current_op["data"]["y"]);
                JObject param = new JObject();
                param.Add("delta", current_op["data"]["delta"]);
                op_object.Add("param", param);

                op_list.Remove(current_op);
                this.insert(op_object);
                return true;
            }

            /// 8. keyboard删除Copy,Paste,Save前的control键
            if (current_op["type"].ToString() == Operation.Copy.ToString()
                || current_op["type"].ToString() == Operation.Save.ToString()
                || current_op["type"].ToString() == Operation.Paste.ToString()) {
                if (last_op_1 != null && last_op_1["type"].ToString() == Operation.FunctionKey.ToString()
                    && (last_op_1["param"]["keydata"].ToString() == "LControlKey" || last_op_1["param"]["keydata"].ToString() == "RControlKey")) {
                    op_list.Remove(last_op_1);
                }
            }

            /// -1.来自chrome的operation
            if (current_op["src"].ToString() == "chrome") {

                /// 如果上一个是paste，去掉当前textinput
                if (current_op["type"].ToString() == Operation.TextInput.ToString() &&
                    last_op_1 != null &&
                    last_op_1["src"].ToString() == "chrome" &&
                    last_op_1["type"].ToString() == Operation.Paste.ToString()) {
                    if (Math.Abs(((long)current_op["timestamp_ms"] - (long)last_op_1["timestamp_ms"])) < 500) {
                        op_list.Remove(current_op);
                        return true;

                    }
                }


                /// 替代前面时间戳与其相近的操作
                long current_ts_ms = (long)current_op["timestamp_ms"];
                int i = op_list.Count - 2;
                while (i >= 0) {
                    var op_tmp = op_list[i];
                    if ((op_tmp["src"].ToString() == "win") 
                        && op_tmp["type"].ToString() != Operation.WindowFocusChange.ToString() 
                        && current_ts_ms - (long)op_tmp["timestamp_ms"] < 500) 
                    {
                        op_list.Remove(op_tmp);
                    }
                    i--;
                }

                /// 合并UpdateTab
                if (current_op["type"].ToString() == Operation.UpdateTab.ToString() &&
                    last_op_1 != null && last_op_1["type"].ToString() == Operation.UpdateTab.ToString()
                    ) {
                    op_list.Remove(last_op_1);
                }
                /// 合并SwitchTab
                if (current_op["type"].ToString() == Operation.SwitchTab.ToString() &&
                    last_op_1 != null && last_op_1["type"].ToString() == Operation.SwitchTab.ToString()
                    ) {
                    op_list.Remove(last_op_1);
                }
            }

            return true;
        }



        public static string get_text_append(string before, string after) {
            int index = 0;
            while (index < before.Length && index < after.Length && before[index] == after[index]) {
                index++;
            }

            if (index == before.Length && index == after.Length) {
                return "";
            } else {
                return after.Substring(index);
            }
        }

        public static bool compare_element(JObject element1, JObject element2) {
            if (element1 == null || element2 == null) { return false; }


            if (element1.ContainsKey("autoids") && element2.ContainsKey("autoids")
                && ((JArray)element1["autoids"]).Count > 0
                && ((JArray)element2["autoids"]).Count == ((JArray)element1["autoids"]).Count) {

                for (int i = 0; i < ((JArray)element1["autoids"]).Count; i++) {
                    if (element1["autoids"][i]["classname"].ToString() != element2["autoids"][i]["classname"].ToString()
                        || element1["autoids"][i]["name"].ToString() != element2["autoids"][i]["name"].ToString()
                        || element1["autoids"][i]["autoid"].ToString() != element2["autoids"][i]["autoid"].ToString()
                        ||  element1["autoids"][i]["control_type"].ToString() != element2["autoids"][i]["control_type"].ToString()) {
                        return false;
                    }
                }
                return true;
            }


            return false;
        }

    }


}
