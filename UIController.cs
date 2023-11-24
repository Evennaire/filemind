using CefSharp.Structs;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Sunny.UI.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Xml.Linq;
//using System.Windows.Automation;
using UIAutomationClient;

namespace WinEvents {
    public static class UIController {

        public static CUIAutomation cui = new CUIAutomation();

        public static bool check_empty(IUIAutomationElement element) {
            string autoid = element.CurrentAutomationId;
            string name = element.CurrentName;
            string classname = element.CurrentClassName;
            return autoid == "" && name == "" && classname == "";
        }

        public static string get_process() {
            IntPtr handle = GetForegroundWindow();
            while (true) {
                IntPtr parent = GetParent(handle);
                if (parent != IntPtr.Zero) {
                    handle = parent;
                } else break;
            }

            if (handle != null && handle != IntPtr.Zero) {
                try {
                    IUIAutomationElement top_window = cui.ElementFromHandle(handle);
                    if (top_window != null) {
                        Process p = Process.GetProcessById(top_window.CurrentProcessId);
                        string process_name = p.ProcessName;
                        return process_name;
                    }
                } catch {
                    return "";
                }

            }

            return "";

        }

        public static IUIAutomationElement get_top_window_element(JObject target_top_window=null) {
            // get top window
            IntPtr handle = IntPtr.Zero;

            if (target_top_window != null) {
                IUIAutomationElement desktop = getRootElement();
                IUIAutomationTreeWalker walker = cui.ControlViewWalker;
                IUIAutomationElement child= walker.GetFirstChildElement(desktop);
                List<IUIAutomationElement> windows = FindAll(desktop, 1, target_top_window["title"].ToString(), "", "", "Window", max_depth: 5);
                //IUIAutomationCondition condition1 = cui.CreatePropertyCondition(UIA_PropertyIds.UIA_ControlTypePropertyId, UIA_ControlTypeIds.UIA_WindowControlTypeId);
                //IUIAutomationElementArray windows = cui.GetRootElement().FindAll(TreeScope.TreeScope_Descendants, condition1);
                if (windows != null) {
                    Console.WriteLine("find all windows cnt: " + windows.Count);
                    for (int i = 0; i < windows.Count; i++) {
                        IUIAutomationElement window = windows[i];
                        Console.WriteLine("window: " + window.CurrentName);
                        if (Process.GetProcessById(window.CurrentProcessId).ProcessName == target_top_window["process_name"].ToString()
                            && window.CurrentName == target_top_window["title"].ToString()) {
                            handle = window.CurrentNativeWindowHandle;
                        }
                    }
                } else {
                    Console.WriteLine("find all windows: 0");
                }
            }
            
            if (handle == IntPtr.Zero) {
                handle = GetForegroundWindow();

                while (true) {
                    IntPtr parent = GetParent(handle);
                    if (parent != IntPtr.Zero) {
                        handle = parent;
                    } else break;
                }
            }
            IUIAutomationElement top_window = null;
            if (handle != null && handle != IntPtr.Zero) {
                try {
                    top_window = cui.ElementFromHandle(handle);
                } catch { }
            }
            return top_window;
        }

        public static JObject get_top_window(ref IUIAutomationElement top_window) {
            IntPtr handle = GetForegroundWindow();
            while (true) {
                IntPtr parent = GetParent(handle);
                if (parent != IntPtr.Zero) {
                    handle = parent;
                } else break;
            }
            JArray autoids = new JArray();
            string process_name = "";
            string title = "";
            string path = "";


            if (handle != null && handle != IntPtr.Zero) {
                try {
                    top_window = cui.ElementFromHandle(handle);


                    if (top_window != null) {
                        autoids = getAutoIds(top_window);

                        Process p = Process.GetProcessById(top_window.CurrentProcessId);
                        process_name = p.ProcessName;
                        if (process_name == "explorer") {
                            title = top_window.CurrentName;
                        } else {
                            title = p.MainWindowTitle;
                        }
                        
                        path = p.MainModule.FileName;
                    }
                } catch {
                    top_window = null;
                }

            }

            /// 如果是excel，记录sheet信息
            string sheet_name = "";
            if (top_window != null && process_name == "EXCEL") {
                IUIAutomationCondition condition = cui.CreatePropertyCondition(UIA_PropertyIds.UIA_ClassNamePropertyId, "ExcelBookTabControl");
                IUIAutomationElement ExcelBookTabControl = top_window.FindFirst(TreeScope.TreeScope_Descendants, condition);
                IUIAutomationTreeWalker walker = cui.ControlViewWalker;
                if (ExcelBookTabControl != null) {
                    IUIAutomationElement sheet = walker.GetNextSiblingElement(ExcelBookTabControl);
                    while (sheet != null) {
                        if (walker.GetFirstChildElement(sheet) != null) {
                            sheet_name = sheet.CurrentAutomationId;
                            break;
                        }
                        sheet = walker.GetNextSiblingElement(sheet);
                    }
                }

            }

            JObject top_window_info = new JObject {
                { "autoids", autoids },
                { "handle", handle.ToInt64() },
                { "process_name", process_name },
                { "title", title },
                { "path", path },
                { "changed", "false" },
                { "sheet", sheet_name }
            };
            return top_window_info;

        }

        public static JObject getContext() {
            JObject o = new JObject();
            List<string> windows_list = new List<string>();
            //enum all desktop windows 
            EnumWindows(delegate (IntPtr hWnd, int lParam) {
                WindowInfo wnd = new WindowInfo();
                StringBuilder sb = new StringBuilder(256);

                //get hwnd
                wnd.hWnd = hWnd;

                // 获取窗口的进程和线程id
                uint dwHwndProcessID;
                uint dwHwndThreadID = GetWindowThreadProcessId(hWnd, out dwHwndProcessID);

                //get window name
                if (dwHwndProcessID != Process.GetCurrentProcess().Id || dwHwndThreadID == GetCurrentThreadId()) {
                    GetWindowTextW(hWnd, sb, sb.Capacity);
                    wnd.szWindowName = sb.ToString();
                    if (wnd.szWindowName.Length != 0 && IsAltTabWindow(wnd.hWnd) && wnd.szWindowName != Utils.window_name)
                        windows_list.Add(wnd.szWindowName);
                    //get window class 
                    //GetClassNameW(hWnd, sb, sb.Capacity);
                    //wnd.szClassName = sb.ToString();
                }
                return true;
            }, 0);

            //去掉“任务切换”窗口
            if (windows_list.Exists(t => t == "任务切换")) {
                windows_list.Remove("任务切换");
            }
            o.Add("windows_cnt", windows_list.Count); //当前窗口数量
            JArray windows_array = new JArray(windows_list);
            o.Add("windows_list", windows_array);
            o.Add("changed", "false");
            return o;
        }

        public static JArray get_clipboard() {
            JArray clipboard_obj = new JArray();

            // GetDataObject获取当前剪贴板上的数据
            IDataObject data;
            try {
                data = Clipboard.GetDataObject();
            } catch {
                return clipboard_obj;
            }

            string text = "";
            // 将数据与指定的格式进行匹配，返回bool
            if (data.GetDataPresent(DataFormats.Text)) {
                // GetData检索数据并指定一个格式  
                text = (string)data.GetData(DataFormats.Text);
                clipboard_obj.Add(text);
            } else if (data.GetDataPresent(typeof(Bitmap))) {
                Bitmap map = (Bitmap)data.GetData(typeof(Bitmap));//将图片数据存到位图中
                string path = "./tmp/pic.bmp";
                //map.Save(path);//保存图片
                clipboard_obj.Add(path);
            } else if (data.GetDataPresent(DataFormats.FileDrop)) {
                string[] file_paths = (string[])data.GetData(DataFormats.FileDrop);
                foreach (string file_path in file_paths) {
                    clipboard_obj.Add(file_path);
                }
            }
            return clipboard_obj;
        }


        public static string getText(IUIAutomationElement element) {
            string text = null;
            try {
                if (element != null) {
                    var textPattern = element.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId);
                    var valuePattern = element.GetCurrentPattern(UIA_PatternIds.UIA_ValuePatternId);
                    if (textPattern != null) {
                        var textpattern = (IUIAutomationTextPattern)textPattern;
                        text = textpattern.DocumentRange.GetText(-1).TrimEnd('\r'); // often there is an extra '\r' hanging off the end.
                    } else if (valuePattern != null) {
                        var valuepattern = (IUIAutomationValuePattern)valuePattern;
                        text = valuepattern.CurrentValue;
                    } else {
                        text = ""; //element.CachedName;
                    }
                    return text;
                }
            } catch (COMException) {
                text = "";
            } catch (Exception) {
                text = "";
            }
            return text;
        }

        public static string getText(object element) {
            if (element is IUIAutomationElement) {
                return getText((IUIAutomationElement)element);
            } else if (element is IUIAutomationTextRange) {
                return (element as IUIAutomationTextRange).GetText(-1).TrimEnd('\r');
            } else {
                return "";
            }
        }



        public static string getTextCached(IUIAutomationElement element) {
            string text = null;
            try {
                if (element != null) {
                    var textPattern = element.GetCachedPattern(UIA_PatternIds.UIA_TextPatternId);
                    var valuePattern = element.GetCachedPattern(UIA_PatternIds.UIA_ValuePatternId);
                    if (textPattern != null) {
                        var textpattern = (IUIAutomationTextPattern)textPattern;
                        text = textpattern.DocumentRange.GetText(-1).TrimEnd('\r'); // often there is an extra '\r' hanging off the end.
                    } else if (valuePattern != null) {
                        var valuepattern = (IUIAutomationValuePattern)valuePattern;
                        text = valuepattern.CurrentValue;
                    } else {
                        text = ""; //element.CachedName;
                    }
                    return text;
                }
            } catch (COMException) {
                text = "";
            } catch (Exception) {
                text = "";
            }
            return text;
        }

        public static bool getElementInfo(IUIAutomationElement element, JObject element_obj) {
            if (element == null) {
                return false;
            }

            element_obj.RemoveAll();
            element_obj.Add("text", getText(element));
            element_obj.Add("autoids", getAutoIds(element));

            return true;
        }

        public static bool getTextRangeInfo(IUIAutomationTextRange text_range, JObject element_obj) {
            if (text_range == null) {
                return false;
            }

            IUIAutomationElement element_enclosure = text_range.GetEnclosingElement();
            string enclosing_autoid = null;
            try {
                enclosing_autoid = element_enclosure.CurrentAutomationId;
            } catch { }

            if (enclosing_autoid != null && enclosing_autoid == "Body") {
                try {

                    var textPattern = element_enclosure.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId);
                    if (textPattern != null) {
                        IUIAutomationTextPattern textpattern = (IUIAutomationTextPattern)textPattern;
                        IUIAutomationTextRangeArray range_arr = textpattern.GetVisibleRanges();
                        for (int i = 0; i < range_arr.Length; i++) {
                            IUIAutomationTextRange range_i = range_arr.GetElement(i);
                            if (range_i.GetText(-1).Trim() == text_range.GetText(-1).Trim()) {//text_range.Equals(range_i)
                                JObject range_obj = new JObject();
                                dump_textrange_info(range_i, ref range_obj, i);
                                element_obj["text"] = range_obj["text"];
                                element_obj["autoids"] = getAutoIds(element_enclosure);
                                ((JArray)element_obj["autoids"]).AddFirst(range_obj);
                                return true;
                            }
                            
                        }

                    }
                } catch {  }
                
            }

            return false;
        }

        public static JArray getAutoIds(IUIAutomationElement element) {
            //TryGetCurrentProperty; while? if-break
            JArray autoids = new JArray();
            try {
                string autoid = element.CurrentAutomationId;
                string name = element.CurrentName;
                string classname = element.CurrentClassName;
                string controltype = getControlTypeStringbyId(element.CurrentControlType);
                string process_name = Process.GetProcessById(element.CurrentProcessId).ProcessName;

                while (autoid != "" || name != "" || classname != "" || controltype != "") {
                    //if (autoid == null && name == null) break;
                    JObject temp = new JObject();
                    temp.Add("autoid", autoid);
                    temp.Add("name", name);
                    temp.Add("classname", classname);
                    temp.Add("control_type", controltype);
                    temp.Add("process_name", process_name);
                    //temp.Add("text", getText(element));
                    temp.Add("left", element.CurrentBoundingRectangle.left);
                    temp.Add("right", element.CurrentBoundingRectangle.right);
                    temp.Add("top", element.CurrentBoundingRectangle.top);
                    temp.Add("bottom", element.CurrentBoundingRectangle.bottom);
                    //Console.WriteLine("{0}, {1}",temp["autoid"].ToString(), temp["name"].ToString());
                    autoids.Add(temp);

                    // 如果是window下的，则只记录到window层
                    if (controltype == getControlTypeStringbyId(UIA_ControlTypeIds.UIA_WindowControlTypeId)) {
                        break;
                    }

                    IUIAutomationTreeWalker walker = cui.ControlViewWalker;
                    element = walker.GetParentElement(element);
                    if (element != null) {
                        autoid = element.CurrentAutomationId;
                        name = element.CurrentName;
                        classname = element.CurrentClassName;
                        controltype = getControlTypeStringbyId(element.CurrentControlType);
                    } else {
                        break;
                    }
                }
            } catch (Exception e){ 
                Console.WriteLine(e);
                return new JArray(); 
            }
            return autoids;
        }


        public static IUIAutomationElement getElementFromCursor(int x, int y) {
            CursorPoint cp = new CursorPoint(x, y);
            GetPhysicalCursorPos(ref cp);
            System.Windows.Point point = new System.Windows.Point(cp.X, cp.Y);
            IUIAutomationElement element = null;

            tagPOINT p = new tagPOINT();
            p.x = (int)point.X;
            p.y = (int)point.Y;
            try {
                element = cui.ElementFromPoint(p);
            } catch (COMException) {
                return null;
            } catch (TimeoutException) {
            } catch (Exception) {
            }


            //UIElement.highlight(element);
            return element;
        }

        public static IUIAutomationElement getFocusedElement() {
            IUIAutomationElement element = null;
            try {
                element = cui.GetFocusedElement();
            } catch (COMException) {
                //return null;
                Task.Factory.StartNew(() => {
                    try {
                        element = cui.GetFocusedElement();
                    }
                     catch (Exception) { }
                }).Wait();
            } catch (Exception) { }


            return element;
        }

        public static IUIAutomationElement getRootElement() {
            IUIAutomationElement element = null;
            try {
                element = cui.GetRootElement();
            } catch (COMException) {
                //return null;
                Task.Factory.StartNew(() => { element = cui.GetRootElement(); }).Wait();
            } catch (ArgumentException) { } catch (Exception) { }


            return element;
        }


        public static IUIAutomationElement getElementInfoFromCursor(int x, int y, JObject element_obj, bool thread = false) {
            IUIAutomationElement element = getElementFromCursor(x, y);
            if (element == null) {
                if (thread) {
                    element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
                }
                return null;
            }
            /*
            while (check_empty(element)) {
                IUIAutomationTreeWalker walker = cui.ControlViewWalker;
                element = walker.GetParentElement(element);
            }
            */

            getElementInfo(element, element_obj);
            /*
            // 针对word特殊处理：获取点击了哪一段textRange，对每一段textrange进行排查
            if (element_obj["autoids"].Count() > 0
                && element_obj["autoids"][0]["autoid"].ToString() == "Body"
                && element_obj["autoids"][0]["control_type"].ToString() == "Edit") {

                var textPattern = element.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId);
                if (textPattern != null) {
                    IUIAutomationTextPattern textpattern = (IUIAutomationTextPattern)textPattern;
                    CursorPoint cp = new CursorPoint(x, y);
                    GetPhysicalCursorPos(ref cp);
                    System.Windows.Point point = new System.Windows.Point(cp.X, cp.Y);
                    tagPOINT p = new tagPOINT();
                    p.x = (int)point.X;
                    p.y = (int)point.Y;


                    IUIAutomationTextRange range = textpattern.RangeFromPoint(p);
                    if (range != null) {
                        JObject range_obj = new JObject();
                        //range.Compare
                        dump_textrange_info(range, ref range_obj, 0);
                        p.x = (int)range_obj["left"];
                        p.y = (int)range_obj["top"];

                    }

                    IUIAutomationTextRangeArray array = textpattern.GetVisibleRanges();
                    for (int i = 0; i < array.Length; i++) {
                        IUIAutomationTextRange range_i = array.GetElement(i);

                        JObject range_obj = new JObject();
                        dump_textrange_info(range_i, ref range_obj, i);
                        //Console.WriteLine("comparing " + p.y + " to " + range_obj);
                        if (p.y + 1 >= (int)range_obj["top"]
                            && p.y - 1 <= (int)range_obj["bottom"]
                            && p.x + 1 >= (int)range_obj["left"]
                            && p.x - 1 <= (int)range_obj["right"]) {
                            //highlight(range_obj);
                            // 当前range作为element
                            element_obj["text"] = range_obj["text"];
                            ((JArray)element_obj["autoids"]).AddFirst(range_obj);

                            break;
                        }
                    }


                }

            }

            */

            if (element_obj["autoids"].Count() > 0 && (element_obj["autoids"][0]["autoid"].ToString() == "ThreadWaitDialogWindow" ||
                                                       element_obj["autoids"][0]["autoid"].ToString() == "ThreadedWaitDialogWindow")) {
                if (thread) {
                    element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
                }
                return null;
            }

            //Console.WriteLine(element_obj.ToString());
            //highlight(element);

            //UIElement.get_cursor_type();

            if (thread) {
                element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
            }

            return element;
        }


        public static IUIAutomationElement getFocusedElementInfo(JObject element_obj, bool thread = false) {
            Utils.stopwatch.Restart();

            IUIAutomationElement element = getFocusedElement();
            if (element == null) {

                if (thread) {
                    element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
                }
                return null;

            }

            // win11 excel
            if (element.CurrentClassName == "EXCEL6" 
                && element.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId) == null
                && element.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId) == null)
            {
                var walker = cui.ControlViewWalker;
                var parent = walker.GetParentElement(element);
                IUIAutomationCondition condition = cui.CreatePropertyCondition(UIA_PropertyIds.UIA_AutomationIdPropertyId, "CellEdit");
                var celledit = parent.FindFirst(TreeScope.TreeScope_Descendants, condition);
                if (celledit != null)
                {
                    element = celledit;
                }
            }


            Utils.stopwatch.Stop();
            TimeSpan tt = Utils.stopwatch.Elapsed;
            double at = tt.TotalMilliseconds;
            //Console.WriteLine("get focused element split run time: " + at.ToString());
            Utils.stopwatch.Restart();
            //highlight(element);

            getElementInfo(element, element_obj);


            /*
            if (element_obj["autoids"].Count() > 0) {
                bool is_edit = false;
                int document_depth = -1;
                // 针对word特殊处理：获取当前焦点在哪一段textRange，对每一段【直属】textrange进行排查并补充autoid信息
                for (int parent_depth = 0; parent_depth < element_obj["autoids"].Count(); parent_depth++) {
                    if (element_obj["autoids"][parent_depth]["classname"].ToString() == "_WwG"
                        && element_obj["autoids"][parent_depth]["control_type"].ToString() == "Document"
                        && element_obj["autoids"].Count() > parent_depth
                        && element_obj["autoids"][parent_depth+1]["control_type"].ToString() == "Pane") {
                        is_edit = true;
                        document_depth = parent_depth;
                    }
                }
                if (is_edit) {
                    var textPattern = element.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId);
                    if (textPattern != null) {
                        IUIAutomationTextPattern textpattern = (IUIAutomationTextPattern)textPattern;

                        IUIAutomationTextRangeArray range_arr = textpattern.GetSelection();
                        if (range_arr != null && range_arr.Length > 0) {
                            IUIAutomationTextRange range = range_arr.GetElement(0);
                            JObject selected_range_obj = new JObject();
                            dump_textrange_info(range, ref selected_range_obj, 0);
                            //highlight(selected_range_obj, "blue");
                            int x = ((int)selected_range_obj["left"] + (int)selected_range_obj["right"])/ 2;
                            int y = ((int)selected_range_obj["top"] + (int)selected_range_obj["bottom"]) /2;

                            element = range.GetEnclosingElement();
                            IUIAutomationTextRangeArray array = textpattern.GetVisibleRanges();
                            for (int i = 0; i < array.Length; i++) {
                                IUIAutomationTextRange range_i = array.GetElement(i);
                                IUIAutomationElement element_enclosure = range_i.GetEnclosingElement();
                                string enclosing_autoid = null;
                                try {
                                    enclosing_autoid = element_enclosure.CurrentAutomationId;
                                } catch (ArgumentException) {
                                }
                                JObject range_obj = new JObject();
                                dump_textrange_info(range_i, ref range_obj, i);
                                if (y + 1 >= (int)range_obj["top"]
                                    && y - 1 <= (int)range_obj["bottom"]
                                    && x + 1 >= (int)range_obj["left"]
                                    && x - 1 <= (int)range_obj["right"]) {
                                    //highlight(range_obj);

                                    if (enclosing_autoid != null && enclosing_autoid == "Body") {
                                        // 当前range作为element
                                        element_obj["text"] = range_obj["text"];
                                        element_obj["autoids"] = getAutoIds(element_enclosure);
                                        ((JArray)element_obj["autoids"]).AddFirst(range_obj);
                                    } else {
                                        // 把enclosing element作为焦点element
                                        //highlight(element_enclosure);
                                        element_obj["text"] = getText(element_enclosure);
                                        element_obj["autoids"] = getAutoIds(element_enclosure);
                                    }



                                    break;
                                }
                            }
                        }

                    }

                    
                } // 针对PPT特殊处理
                else if (get_process() == "POWERPNT"
                         && element_obj["autoids"][0]["control_type"].ToString() == "Custom"
                         && element_obj["autoids"].Count() > 1
                         && element_obj["autoids"][1]["autoid"].ToString() == "SlidePane") {
                    //Console.WriteLine("ppt editing");
                    var selectionPattern = element.GetCurrentPattern(UIA_PatternIds.UIA_SelectionPatternId);
                    if (selectionPattern != null) {
                        IUIAutomationSelectionPattern selectionpattern = (IUIAutomationSelectionPattern)selectionPattern;
                        IUIAutomationElementArray selected_arr = selectionpattern.GetCurrentSelection();
                        IUIAutomationElement selected = null;
                        if (selected_arr.Length == 1) {
                            selected = selected_arr.GetElement(0);
                        }
                        if (selected != null) {
                            //highlight(selected);
                            element_obj["autoids"] = getAutoIds(selected);
                            element_obj["text"] = getText(selected);
                        }
                        
                    }
                }

            } 
            */
            
            
           

            if (thread) {
                element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
            }


            Utils.stopwatch.Stop();
            tt = Utils.stopwatch.Elapsed;
            at = tt.TotalMilliseconds;
            //Console.WriteLine("get focused element total run time: " + at.ToString());

            return element;
        }



        public static void highlight(IUIAutomationElement element, string color="red") {
            highlight((int)element.CurrentBoundingRectangle.left,
                      (int)element.CurrentBoundingRectangle.top,
                      (int)element.CurrentBoundingRectangle.right - element.CurrentBoundingRectangle.left,
                      (int)element.CurrentBoundingRectangle.bottom - element.CurrentBoundingRectangle.top, color);
        }

        public static void highlight(JObject element_obj, string color="red", int offset_x=0, int offset_y=0) {
            JObject target = null;
            if (element_obj.ContainsKey("left")) {
                target = element_obj;
            } else if (element_obj.ContainsKey("autoids") && (element_obj["autoids"] as JArray).Count > 0) {
                target = element_obj["autoids"][0] as JObject;
            }

            if (target == null) return;

            highlight((int)target["left"] + offset_x,
                      (int)target["top"] + offset_y,
                      (int)target["right"] - (int)target["left"],
                      (int)target["bottom"] - (int)target["top"],
                      color);
        }

        public static void highlight(int left, int top, int width, int height, string color="red") {
            try {
                Color c = Color.Red;
                if (color == "red") {
                    c = Color.Red;
                } else if (color == "blue") {
                    c = Color.Blue;
                }

                IntPtr desktopPtr = GetDC(IntPtr.Zero);
                Graphics g = Graphics.FromHdc(desktopPtr);
                Pen b = new Pen(c, 2);
                g.DrawRectangle(b, new Rectangle(left, top, width, height));

                g.Dispose();
                ReleaseDC(IntPtr.Zero, desktopPtr);
            } catch { }
        }




















        // ======================= 记录 UI tree ===========================




        static public void thread_run(List<JObject> ui_list, int event_index, string task_token, Form1_Main form) {
            Thread.Sleep(200);

            Thread t = null;
            Task task = Task.Run(() => {
                t = Thread.CurrentThread;

                try {
                    Stopwatch alltime = new Stopwatch();
                    alltime.Start();

                    var element_arr = cache_uitree(event_index, task_token, form);
                    record_uitree_run(element_arr, ui_list, event_index);

                    alltime.Stop();
                    TimeSpan tt = alltime.Elapsed;
                    double at = tt.TotalMilliseconds;
                    //Console.WriteLine("RECORD total run time: " + at.ToString());
                } catch (AccessViolationException) {
                    //Console.WriteLine("RECORD canceled");
                }
                

            });
            if (!task.Wait(TimeSpan.FromMilliseconds(500))) {
                //Console.WriteLine("RECORD thread timeout");
                //if (t != null) {
                    //t.Abort();
                    //Console.WriteLine("RECORD aborted");
                //}
            }
            
            
        }

        static public IUIAutomationElementArray cache_uitree(int event_idx=0, string task_token=null, Form1_Main form=null, JObject target_top_window = null) {
            if (task_token != null) {
                string this_frame = UITree.capture_screen(task_token, event_idx);
            }
            List<string> disabled_process = new List<string> { 
                "WeChat", 
                "Notion", 
                "Code",  
                "Typora",
                "MATLAB",
            };

            // get top window
            IUIAutomationElement top_window = get_top_window_element(target_top_window);

            // check top window
            if (top_window == null) {
                Console.WriteLine("top window is null");
                return null;
            }
            try {
                Process p = Process.GetProcessById(top_window.CurrentProcessId);
                string process_name = p.ProcessName;
                string title = p.MainWindowTitle;

                if (form != null) {
                    form.update_app(process_name);
                }

                if (process_name == "chrome" || title == "PCHelper") return null;

                // 去掉无法记录的窗口
                //Console.WriteLine(process_name);
                //Console.WriteLine(title);
                if (disabled_process.Contains(process_name)) {
                    return null;
                }

                if (top_window == null) return null;
            } catch { return null; }


            // cache top window
            IUIAutomationCacheRequest request = cui.CreateCacheRequest();
            request.TreeScope = TreeScope.TreeScope_Element | TreeScope.TreeScope_Descendants;
            request.AddProperty(UIA_PropertyIds.UIA_NamePropertyId);
            request.AddProperty(UIA_PropertyIds.UIA_ClassNamePropertyId);
            request.AddProperty(UIA_PropertyIds.UIA_AutomationIdPropertyId);
            request.AddProperty(UIA_PropertyIds.UIA_ControlTypePropertyId);
            request.AddProperty(UIA_PropertyIds.UIA_BoundingRectanglePropertyId);
            request.AddPattern(UIA_PatternIds.UIA_TextPatternId);
            request.AddPattern(UIA_PatternIds.UIA_ValuePatternId);
            //request.TreeFilter = cui.ContentViewCondition;

            IUIAutomationCondition condition = cui.CreateTrueCondition();
            IUIAutomationElementArray element_arr = null;
            try {
                element_arr = top_window.FindAllBuildCache(TreeScope.TreeScope_Element, condition, request);
            } catch (Exception e) { Console.WriteLine(e.Message); }

            if (element_arr == null || element_arr.Length == 0) return null;

            return element_arr;
            // record
            //record_uitree_run(element_arr, uitree_arr, event_idx);


            
        }

        public static void record_uitree_run(IUIAutomationElementArray element_arr, List<JObject> uitree_arr, int event_idx=0) {
            if (element_arr == null) return;

            JObject uitree = new JObject();
            uitree.Add("type", "accessibility");
            
            try {
                //Console.WriteLine("RECORD uitree " + element_arr.GetElement(0).CachedName + " RUN " + Thread.CurrentThread.ManagedThreadId.ToString());
                dump_element_info(element_arr.GetElement(0), ref uitree);
                record_uitree_recursively_cache(element_arr.GetElement(0), 1, ref uitree);
            } catch {
                Console.WriteLine("record failed");
                uitree.RemoveAll();
            }

            JObject uitree_obj = new JObject();
            uitree_obj.Add("event_index", event_idx);
            uitree_obj.Add("uitree", uitree);
            uitree_arr.Add(uitree_obj);
            //Console.WriteLine("RECORD uitree end " + Thread.CurrentThread.ManagedThreadId.ToString());
        }

        public static void record_uitree_recursively_cache(IUIAutomationElement node, int level, ref JObject obj) {
            
            // 针对word中的段落
            if (obj["autoid"].ToString() == "Body" && obj["control_type"].ToString() == "Edit") {
                // 把TextRange作为段落，
                // todo:【不属于除Edit外任何Elemen的纯文本】即如果enclosingelement不是Edit，就不记录
                // 目前会出现argument exception，问题是cache的时候没有把enclosure cache到
                var textPattern = node.GetCachedPattern(UIA_PatternIds.UIA_TextPatternId);
                if (textPattern != null) {
                    JArray visible_children_array = new JArray();

                    var textpattern = (IUIAutomationTextPattern)textPattern;
                    IUIAutomationTextRangeArray array = textpattern.GetVisibleRanges();

                    for (int i = 0; i < array.Length; i++) {
                        IUIAutomationTextRange range = array.GetElement(i);
                        JObject obj_child = new JObject();
                        dump_textrange_info(range, ref obj_child, i);

                        visible_children_array.Add(obj_child);
                    }
                    obj.Add("children", visible_children_array);
                }
            }

            IUIAutomationElementArray children = node.GetCachedChildren();
            if (children == null) return;

            JArray children_array = new JArray();
            for (int i = 0; i < children.Length; i++) {
                IUIAutomationElement child = children.GetElement(i);

                JObject obj_child = new JObject();
                dump_element_info(child, ref obj_child);
                record_uitree_recursively_cache(child, level + 1, ref obj_child);
                children_array.Add(obj_child);
            }
            if (obj.ContainsKey("children")) {
                obj["children"] = new JArray(obj["children"].Concat(children_array));
            } else {
                obj.Add("children", children_array);
            }

        }

        public static void dump_element_info(IUIAutomationElement element, ref JObject obj) {
            if (element != null) {
                obj.Add("name", element.CachedName);
                obj.Add("classname", element.CachedClassName);
                obj.Add("autoid", element.CachedAutomationId);
                obj.Add("control_type", getControlTypeStringbyId(element.CachedControlType));// ref: UIA_ControlTypeIds
                obj.Add("left", element.CachedBoundingRectangle.left);
                obj.Add("right", element.CachedBoundingRectangle.right);
                obj.Add("top", element.CachedBoundingRectangle.top);
                obj.Add("bottom", element.CachedBoundingRectangle.bottom);
                string text = "";
                try {
                    text = getTextCached(element);
                } catch { }
                obj.Add("text", text);
            }
        }


        public static void dump_textrange_info(IUIAutomationTextRange range, ref JObject obj, int visible_index) {
            string type = "TextRange"; // 自定义类型
            string name = "";
            string classname = "";
            string autoid = visible_index.ToString(); // 记录是parentelement的第几个visible text range
            string text = range.GetText(-1).TrimEnd('\r');
            Array bbox = range.GetBoundingRectangles(); // [x, y, width, height]*n

            List<int> lefts = new List<int>();
            List<int> rights = new List<int>();
            List<int> tops = new List<int>();
            List<int> bottoms = new List<int>();
            for (int i = 0; i < bbox.Length / 4; i++) {
                lefts.Add((int)(double)bbox.GetValue(i * 4 + 0));
                rights.Add((int)((double)bbox.GetValue(i * 4 + 0) + (double)bbox.GetValue(i * 4 + 2)));
                tops.Add((int)(double)bbox.GetValue(i * 4 + 1));
                bottoms.Add((int)((double)bbox.GetValue(i * 4 + 1) + (double)bbox.GetValue(i * 4 + 3)));
            }

            obj.Add("control_type", type);
            obj.Add("name", name);
            obj.Add("classname", classname);
            obj.Add("autoid", autoid);
            obj.Add("process_name", "WINWORD");

            if (lefts.Count > 0) {
                obj.Add("left", lefts.Min());
                obj.Add("right", rights.Max());
                obj.Add("top", tops.Min());
                obj.Add("bottom", bottoms.Max());
            } else {
                obj.Add("left", 0);
                obj.Add("right", 0);
                obj.Add("top", 0);
                obj.Add("bottom", 0);
            }
            

            obj.Add("text", text);
        }

        public static string getControlTypeStringbyId(int id) {
            string type = "";
            switch (id) {
                case 50000:
                    type = "Button";
                    break;
                case 50001:
                    type = "Calendar";
                    break;
                case 50002:
                    type = "CheckBox";
                    break;
                case 50003:
                    type = "ComboBox";
                    break;
                case 50004:
                    type = "Edit";
                    break;
                case 50005:
                    type = "Hyperlink";
                    break;
                case 50006:
                    type = "Image";
                    break;
                case 50007:
                    type = "ListItem";
                    break;
                case 50008:
                    type = "List";
                    break;
                case 50009:
                    type = "Menu";
                    break;
                case 50010:
                    type = "MenuBar";
                    break;
                case 50011:
                    type = "MenuItem";
                    break;
                case 50012:
                    type = "ProgressBar";
                    break;
                case 50013:
                    type = "RadioButton";
                    break;
                case 50014:
                    type = "ScrollBar";
                    break;
                case 50015:
                    type = "Slider";
                    break;
                case 50016:
                    type = "Spinner";
                    break;
                case 50017:
                    type = "StatusBar";
                    break;
                case 50018:
                    type = "TabControl";
                    break;
                case 50019:
                    type = "TabItem";
                    break;
                case 50020:
                    type = "Text";
                    break;
                case 50021:
                    type = "ToolBar";
                    break;
                case 50022:
                    type = "ToolTip";
                    break;
                case 50023:
                    type = "Tree";
                    break;
                case 50024:
                    type = "TreeItem";
                    break;
                case 50025:
                    type = "Custom";
                    break;
                case 50026:
                    type = "Group";
                    break;
                case 50027:
                    type = "Thumb";
                    break;
                case 50028:
                    type = "DataGrid";
                    break;
                case 50029:
                    type = "DataItem";
                    break;
                case 50030:
                    type = "Document";
                    break;
                case 50031:
                    type = "SplitButton";
                    break;
                case 50032:
                    type = "Window";
                    break;
                case 50033:
                    type = "Pane";
                    break;
                case 50034:
                    type = "Header";
                    break;
                case 50035:
                    type = "HeaderItem";
                    break;
                case 50036:
                    type = "Table";
                    break;
                case 50037:
                    type = "TitleBar";
                    break;
                case 50038:
                    type = "Separator";
                    break;
                case 50039:
                    type = "SemanticZoom";
                    break;
                case 50040:
                    type = "AppBar";
                    break;
                default:
                    type = "Unknown";
                    break;
            }
            return type;
        }















        // ========================= 执行 ==========================

        public static List<int> get_range_center(IUIAutomationTextRange range) {
            Array bbox = range.GetBoundingRectangles(); // [x, y, width, height]*n

            List<int> lefts = new List<int>();
            List<int> rights = new List<int>();
            List<int> tops = new List<int>();
            List<int> bottoms = new List<int>();
            for (int i = 0; i < bbox.Length / 4; i++) {
                lefts.Add((int)(double)bbox.GetValue(i * 4 + 0));
                rights.Add((int)((double)bbox.GetValue(i * 4 + 0) + (double)bbox.GetValue(i * 4 + 2)));
                tops.Add((int)(double)bbox.GetValue(i * 4 + 1));
                bottoms.Add((int)((double)bbox.GetValue(i * 4 + 1) + (double)bbox.GetValue(i * 4 + 3)));
            }
            int dx = rights.Max()-2;//(int)(lefts.Min() + rights.Max()) / 2;
            int dy = bottoms.Max()-2;//(int)(tops.Min() + bottoms.Max()) / 2;
            return new List<int> { dx, dy };
        }

        public static IUIAutomationTextRange findTextRangeByParent(JObject parent, int index, JArray path) {
            // 找到parent
            if (parent == null) return null;

            IUIAutomationElement parent_element = findElementByAutoIds(parent["origin_info"]["autoids"] as JArray);
            if (parent_element == null) return null;
            if (getControlTypeStringbyId(parent_element.CurrentControlType) != "Edit") {
                return null;
            }

            // 找到第index个TextRange
            var textPattern = parent_element.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId);
            if (textPattern != null) {
                IUIAutomationTextPattern textpattern = (IUIAutomationTextPattern)textPattern;
                IUIAutomationTextRangeArray array = textpattern.GetVisibleRanges();

                IUIAutomationTextRange range = null;
                if (index < array.Length) {
                    range = array.GetElement(index);
                } else {
                    range = array.GetElement(array.Length - 1);
                }
                

                return range;

            }

            return null;
        }

        public static IUIAutomationTextRange findTextRangeByAutoIds(JArray autoids) {
            if (autoids.Count == 0) return null;
            if (autoids[0]["control_type"].ToString() == "TextRange") {
                JArray autoids_edit = new JArray(autoids);
                autoids_edit.RemoveAt(0);
                JObject textrange_autoid = autoids[0] as JObject;
                IUIAutomationElement edit = findElementByAutoIds(autoids_edit);
                if (edit != null) {
                    var textPattern = edit.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId);
                    if (textPattern != null) {
                        IUIAutomationTextPattern textpattern = (IUIAutomationTextPattern)textPattern;
                        IUIAutomationTextRangeArray array = textpattern.GetVisibleRanges();

                        if (textrange_autoid["text"].ToString() == "") {
                            
                            for (int i = 0; i < array.Length; i++) {
                                IUIAutomationTextRange range = array.GetElement(i);
                                string text = range.GetText(-1).TrimEnd('\r');
                                //Console.WriteLine($" compare text range {i} with text {text} with {int.Parse(textrange_autoid["autoid"].ToString())}");
                                if (i == int.Parse(textrange_autoid["autoid"].ToString())) {
                                    return range;
                                }
                            }

                            return array.GetElement(array.Length - 1);

                        } else {
                            for (int i = 0; i < array.Length; i++) {
                                IUIAutomationTextRange range = array.GetElement(i);
                                string text = range.GetText(-1).TrimEnd('\r');
                                //Console.WriteLine($" compare text range {i} with text {text} with {int.Parse(textrange_autoid["autoid"].ToString())}");
                                if (textrange_autoid.ContainsKey("text") && text == textrange_autoid["text"].ToString()) {
                                    //Console.WriteLine("yes");
                                    return range;
                                }
                            }
                        }
                        
                        
                        
                    }
                }
            }
            return null;
        }


        ///通过autoids查找目标元素，定期刷新
        public static IUIAutomationElement findElementByAutoIds(JArray autoids) {
            IUIAutomationElement res = null;
            
            int count_try = 0;
            while (res == null && count_try < 5) {
                if (count_try > 0) { Thread.Sleep(500); }
                count_try += 1;
                Task tryFindElement = Task.Run(() => { res = tryFindElementByAutoIds(autoids); });
                tryFindElement.Wait();
            }
            if (count_try <= 5)
                return res;
            return null;
        }

        public static IUIAutomationElement tryFindElementByAutoIds(JArray autoids) {
            //Console.WriteLine("   ~~ try find element by autoids ");
            if (autoids.Count() == 0) return null;

            if (autoids[0]["classname"].ToString() == "MSTaskListWClass") {
                return null;
            }


            List<IUIAutomationElement> xs = new List<IUIAutomationElement>();

            /// 如果当前topwindow类型相同，则跳过window步骤
            IUIAutomationElement current_window = get_top_window_element();
            int start_index = autoids.Count() - 1;
            if (current_window != null && autoids[autoids.Count - 1]["classname"].ToString() == current_window.CurrentClassName
                && autoids[autoids.Count - 1]["classname"].ToString() != "#32769") {
                start_index = autoids.Count() - 2;
                xs.Add(current_window);
            } else {
                xs.Add(getRootElement());
            }

            int max_len = 5;
            bool is_root = true;
            for (int i = start_index; i >= 0; i--) {
                if (i < autoids.Count() - 1) {
                    max_len = 1;
                    is_root = false;
                }
                JObject element = (JObject)autoids[i];
                //Console.WriteLine($"        --- try find layer {i}" + element.ToString());
                //找同时符合name、autoid、classname的
                List<IUIAutomationElement> ys = new List<IUIAutomationElement>();
                foreach (IUIAutomationElement x in xs) {
                    List<IUIAutomationElement> y = null;
                    Task findall = Task.Run(() => {
                        y = FindTreeViewDescendants(x, 1, element["name"].ToString(), element["autoid"].ToString(), element["classname"].ToString(), element["control_type"].ToString(), max_len, is_root, i==0);
                    });
                    TimeSpan ts = TimeSpan.FromMilliseconds(3000);
                    if (findall.Wait(ts) == true && y != null) {
                        ys = ys.Union(y).ToList();
                        continue;
                    }
                }

                if (ys.Count > 0) {
                    xs = ys;
                    /*
                    Console.WriteLine($"        layer {i} found");
                    foreach (IUIAutomationElement child in xs) {
                        Console.WriteLine(child.CurrentName + " " + child.CurrentClassName +  " " + child.CurrentAutomationId);
                    }
                    */
                    continue;
                } else {
                    xs.Clear();
                }
                //如果前几级元素没找到，继续找下一级
                //如果最后一级元素没有找到，就视作查找失败
                //v,if(i==0)
                //x=null;
                break;
            }


            if (xs.Count > 0) {
                if (xs.Count > 1) {
                    Console.WriteLine("found multiple");
                }
                
                IUIAutomationElement target_x = xs.First();
                
                // 比较parent的name
                if (autoids.Count > 1 ) {
                    string parent_name = autoids[1]["name"].ToString();
                    IUIAutomationTreeWalker walker = cui.ControlViewWalker;
                    foreach (IUIAutomationElement x in xs) {
                        try {
                            IUIAutomationElement parent = walker.GetParentElement(x);
                            if (parent != null && parent.CurrentName == parent_name) {
                                target_x = x;
                                break;
                            }
                        } catch { }
                    }
                }


                return target_x;
            }
            return null;

        }

        /// 通过treeview查找，查找范围包括Element本身和Descedants
        public static List<IUIAutomationElement> FindTreeViewDescendants(IUIAutomationElement rootElement, int treeviewIndex, string target_name, string target_autoid, string target_classname, string target_controltype, int max_depth, bool is_root = false, bool is_leaf = false) {
            //Console.WriteLine("try find " + target_name + " " + target_classname);
            List<IUIAutomationElement> res = new List<IUIAutomationElement>();
            if (rootElement == null) {
                return null;
            }
            bool target_is_window = target_controltype == getControlTypeStringbyId(UIA_ControlTypeIds.UIA_WindowControlTypeId);

            //三个条件都为空时
            if (target_name == "" && target_autoid == "" && target_classname == "")
                return null;

            //for (int i = 1; i < treeviewIndex; i++) Console.Write("    ");
            ////Console.WriteLine(treeviewIndex + " " + rootElement.CurrentName +" " + rootElement.CurrentClassName);
            if (is_root) {
                try {
                    bool flag = true;
                    if (target_name != "" && rootElement.CurrentName != "") {
                        if (target_name != rootElement.CurrentName) {
                            flag = false;
                        }
                    }
                    if (target_autoid != "" && rootElement.CurrentAutomationId != "") {
                        if (target_autoid != rootElement.CurrentAutomationId) {
                            flag = false;
                        }
                    }
                    if (target_classname != "" && rootElement.CurrentClassName != "") {
                        if (target_classname != rootElement.CurrentClassName) {
                            flag = false;
                        }
                    }
                    if (flag) {
                        res.Add(rootElement);
                        if (target_is_window || target_classname == "#32769") {
                            return res;// 对于窗口/桌面，找到一个符合的就够了
                        }

                    }


                } catch { }
            }


            if (treeviewIndex > max_depth) { // 规定最大查找深度
                //Console.WriteLine("max depth exceeded");
                return null;
            }
            IUIAutomationTreeWalker walker = cui.ControlViewWalker;
            IUIAutomationElement elementNode = null;
            try {
                elementNode = walker.GetFirstChildElement(rootElement);
            } catch { }
            
            if (elementNode == null) {
                //Console.WriteLine("no child");
            }

            while (elementNode != null) {
                try {
                    //Console.WriteLine("     child " + (treeviewIndex+1) + " " + elementNode.CurrentName + " " + elementNode.CurrentClassName);
                    bool flag = true;
                    if ((is_leaf || target_classname == "UIItem") && target_name != "" && elementNode.CurrentName != "") {
                        if (target_name != elementNode.CurrentName) {
                            flag = false;
                        }
                    }
                    /*
                    if(target_autoid != ""){
                         if (target_autoid != elementNode.CurrentAutomationId) {
                               flag = false;
                         }
                    }
                    */
                    if (target_controltype != "") {
                        if (target_controltype != getControlTypeStringbyId(elementNode.CurrentControlType)) {
                            flag = false;
                        }
                    }
                    if ((is_leaf || target_classname == "UIItem" || target_is_window) && target_classname != "" && elementNode.CurrentClassName != "") {
                        if (target_classname != elementNode.CurrentClassName) {
                            flag = false;
                        }
                    }
                    if (elementNode.CurrentName == Utils.window_name) flag = false;
                    if (flag) {
                        res.Add(elementNode);
                        if (target_is_window || target_name == "Program Manager") {
                            return res;// 对于窗口/Program Manager，找到一个符合的就够了
                        }

                    } else if (elementNode.CurrentName == "Program Manager") { // Program Manager会卡住
                        return res;
                    }


                } catch { }

                var ret = FindTreeViewDescendants(elementNode, treeviewIndex + 1, target_name, target_autoid, target_classname, target_controltype, max_depth, false, is_leaf);
                if (ret != null) {
                    res = res.Union(ret).ToList();
                }
                if (res.Count > 0 && target_is_window) { break; }
                elementNode = walker.GetNextSiblingElement(elementNode);

            }


            if (res.Count > 0) {
                return res;
            }
            return null;
        }


        public static List<IUIAutomationElement> FindAll(IUIAutomationElement rootElement, int treeviewIndex, string target_name, string target_autoid, string target_classname, string target_controltype, int max_depth) {
            //Console.WriteLine("try find " + target_name + " " + target_classname);
            List<IUIAutomationElement> res = new List<IUIAutomationElement>();
            if (rootElement == null) {
                return null;
            }
            bool target_is_window = target_controltype == getControlTypeStringbyId(UIA_ControlTypeIds.UIA_WindowControlTypeId);

            //三个条件都为空时
            if (target_name == "" && target_autoid == "" && target_classname == "")
                return null;

            //for (int i = 1; i < treeviewIndex; i++) Console.Write("    ");
            //Console.WriteLine(treeviewIndex + " " + rootElement.CurrentName + " " + rootElement.CurrentClassName);
            

            if (treeviewIndex > max_depth) { // 规定最大查找深度
                //Console.WriteLine("max depth exceeded");
                return null;
            }
            IUIAutomationTreeWalker walker = cui.ControlViewWalker;
            IUIAutomationElement elementNode = null;
            try {
                elementNode = walker.GetFirstChildElement(rootElement);
            } catch { }

            if (elementNode == null) {
                //Console.WriteLine("no child");
            }

            while (elementNode != null) {
                try {
                    //Console.WriteLine("     child " + (treeviewIndex+1) + " " + elementNode.CurrentName + " " + elementNode.CurrentClassName);
                    bool flag = true;
                    if (target_name != "" && elementNode.CurrentName != "") {
                        if (target_name != elementNode.CurrentName) {
                            flag = false;
                        }
                    }
                    
                    if(target_autoid != ""){
                         if (target_autoid != elementNode.CurrentAutomationId) {
                               flag = false;
                         }
                    }
                    
                    if (target_controltype != "") {
                        if (target_controltype != getControlTypeStringbyId(elementNode.CurrentControlType)) {
                            flag = false;
                        }
                    }
                    if (target_classname != "" && elementNode.CurrentClassName != "") {
                        if (target_classname != elementNode.CurrentClassName) {
                            flag = false;
                        }
                    }
                    if (elementNode.CurrentName == Utils.window_name) flag = false;
                    if (flag) {
                        res.Add(elementNode);
                    }
                    if (elementNode.CurrentName == "Program Manager") { // Program Manager会卡住
                        return res;
                    }


                } catch { }

                var ret = FindAll(elementNode, treeviewIndex + 1, target_name, target_autoid, target_classname, target_controltype, max_depth);
                if (ret != null) {
                    res = res.Union(ret).ToList();
                }
                if (res.Count > 0 && target_is_window) { break; }
                elementNode = walker.GetNextSiblingElement(elementNode);

            }


            if (res.Count > 0) {
                return res;
            }
            return null;
        }



        public static JObject windowFocusChange(bool isDesktop, JObject top_window) {

            if (isDesktop) { // 1.切换到桌面
                Console.WriteLine("switched to desktop");
                //IntPtr handle = GetThreadDesktop(GetCurrentThreadId());
                //SwitchToThisWindow(handle, true);
                //Console.WriteLine(Thread.CurrentThread.GetApartmentState().ToString());
                Shell32.ShellClass objShel = new Shell32.ShellClass();
                objShel.MinimizeAll();

                return top_window;

            } else {
                if (top_window == null) { return null; }

                string process_name = "";
                if (top_window.ContainsKey("process_name")) {
                    process_name = top_window.Value<string>("process_name");
                }
                string title = "";
                if (top_window.ContainsKey("title")) {
                    title = top_window.Value<string>("title");
                }

                

                if (process_name == "Chrome") { // 2.Chrome浏览器
                    var top_window_element = get_top_window_element();

                    if (get_top_window(ref top_window_element)["process_name"].ToString() == "Chrome") {
                        Console.WriteLine("already in chrome");
                        return top_window;
                    }
                    Process[] processes = Process.GetProcessesByName("Chrome");
                    foreach (Process process in processes) {
                        if (process.MainWindowTitle.Contains("Chrome")) {
                            SwitchToThisWindow(process.MainWindowHandle, true);
                        }
                    }

                    Console.WriteLine("switched to chrome");
                    return top_window;

                } else {  // 3.切换到指定窗口
                    if (title == "" && process_name == get_process()) {
                        Console.WriteLine("Already in process " + process_name);
                        return top_window;
                    }

                    IntPtr windowHandle = IntPtr.Zero;

                    if (process_name != "" && title != "") {
                        Process[] processes = Process.GetProcessesByName(top_window.Value<string>("process_name"));
                        foreach (Process process in processes) {
                            if (process.MainWindowTitle == title) {
                                windowHandle = process.MainWindowHandle;
                            }
                        }
                    }
                    if (windowHandle == IntPtr.Zero && title != "") {
                        windowHandle = FindWindow(null, top_window.Value<string>("title"));
                    }
                    if (windowHandle == IntPtr.Zero && process_name != "") {
                        // explorer单独处理
                        if (process_name == "explorer") {
                            EnumWindows(delegate (IntPtr hWnd, int lParam) {
                                StringBuilder sb = new StringBuilder(256);
                                //get window name
                                GetWindowTextW(hWnd, sb, sb.Capacity);
                                string WindowName = sb.ToString();
                                if (WindowName.Length != 0 && IsAltTabWindow(hWnd)) {

                                    GetWindowThreadProcessId(hWnd, out int processId);
                                    Process process = Process.GetProcessById(processId);
                                    if (process.ProcessName == "explorer" && WindowName != "Program Manager"
                                        && (title == "" || title == WindowName)) {
                                        windowHandle = hWnd;
                                    }
                                }
                                return true;
                            }, 0);
                        } else {
                            Process[] processes = Process.GetProcessesByName(top_window.Value<string>("process_name"));
                            if (processes.Length > 0) {
                                windowHandle = processes[0].MainWindowHandle;
                            }
                        }
                        
                    }


                    if (windowHandle != IntPtr.Zero && IsWindow(windowHandle)) {
                        SwitchToThisWindow(windowHandle, true);
                        Console.WriteLine("Switched to window " + top_window.ToString(Formatting.None) + " " + windowHandle);
                        return top_window;
                    } else {
                        if (process_name == get_process()) { // 找不到窗口，就选择当前process一样的窗口
                            Console.WriteLine("Already in process " + process_name);
                            IUIAutomationElement top_window_element = null;
                            JObject new_top_window_obj = get_top_window(ref top_window_element);
                            JObject new_top_window = new JObject() {
                                { "process_name", process_name },
                                { "title", new_top_window_obj["title"] },
                            };
                            return new_top_window;
                        }
                    }

                }
            }

            return null;
        }













        // ==================== import dll =========================


        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", EntryPoint = "GetParent")]
        public static extern IntPtr GetParent(IntPtr hWnd);

        [DllImport("User32.dll")]
        public static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("User32.dll")]
        public static extern void ReleaseDC(IntPtr hwnd, IntPtr dc);

        public struct CursorPoint {
            public int X;
            public int Y;

            public CursorPoint(int x, int y) {
                X = x; Y = y;
            }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        internal static extern bool GetPhysicalCursorPos(ref CursorPoint lpPoint);

        private delegate bool WNDENUMPROC(IntPtr hWnd, int lParam);
        //用来遍历所有窗口 
        [DllImport("user32.dll")]
        private static extern bool EnumWindows(WNDENUMPROC lpEnumFunc, int lParam);

        public struct WindowInfo {
            public IntPtr hWnd;
            public string szWindowName;
            public string szClassName;
        }

        [DllImport("user32.dll")]
        private static extern int GetWindowTextW(IntPtr hWnd, [MarshalAs(UnmanagedType.LPWStr)] StringBuilder lpString, int nMaxCount);

        [DllImport("kernel32.dll")]
        static extern uint GetCurrentThreadId();


        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [StructLayout(LayoutKind.Sequential)]
        struct TITLEBARINFO {
            public const int CCHILDREN_TITLEBAR = 5;
            public uint cbSize;
            public RECT rcTitleBar;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = CCHILDREN_TITLEBAR + 1)]
            public uint[] rgstate;
        }
        [StructLayout(LayoutKind.Sequential)]
        public struct RECT {
            public int Left, Top, Right, Bottom;

            public RECT(int left, int top, int right, int bottom) {
                Left = left;
                Top = top;
                Right = right;
                Bottom = bottom;
            }

            public RECT(System.Drawing.Rectangle r) : this(r.Left, r.Top, r.Right, r.Bottom) { }

            public int X {
                get { return Left; }
                set { Right -= (Left - value); Left = value; }
            }

            public int Y {
                get { return Top; }
                set { Bottom -= (Top - value); Top = value; }
            }

            public int Height {
                get { return Bottom - Top; }
                set { Bottom = value + Top; }
            }

            public int Width {
                get { return Right - Left; }
                set { Right = value + Left; }
            }

            public System.Drawing.Point Location {
                get { return new System.Drawing.Point(Left, Top); }
                set { X = value.X; Y = value.Y; }
            }

            public System.Drawing.Size Size {
                get { return new System.Drawing.Size(Width, Height); }
                set { Width = value.Width; Height = value.Height; }
            }

            public static implicit operator System.Drawing.Rectangle(RECT r) {
                return new System.Drawing.Rectangle(r.Left, r.Top, r.Width, r.Height);
            }

            public static implicit operator RECT(System.Drawing.Rectangle r) {
                return new RECT(r);
            }

            public static bool operator ==(RECT r1, RECT r2) {
                return r1.Equals(r2);
            }

            public static bool operator !=(RECT r1, RECT r2) {
                return !r1.Equals(r2);
            }

            public bool Equals(RECT r) {
                return r.Left == Left && r.Top == Top && r.Right == Right && r.Bottom == Bottom;
            }

            public override bool Equals(object obj) {
                if (obj is RECT)
                    return Equals((RECT)obj);
                else if (obj is System.Drawing.Rectangle)
                    return Equals(new RECT((System.Drawing.Rectangle)obj));
                return false;
            }

            public override int GetHashCode() {
                return ((System.Drawing.Rectangle)this).GetHashCode();
            }

            public override string ToString() {
                return string.Format(System.Globalization.CultureInfo.CurrentCulture, "{{Left={0},Top={1},Right={2},Bottom={3}}}", Left, Top, Right, Bottom);
            }
        }
        enum GetAncestorFlags {
            GetParent = 1,
            GetRoot = 2,
            GetRootOwner = 3
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", ExactSpelling = true)]
        static extern IntPtr GetAncestor(IntPtr hwnd, GetAncestorFlags flags);

        [DllImport("user32.dll")]
        static extern IntPtr GetLastActivePopup(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool GetTitleBarInfo(IntPtr hwnd, ref TITLEBARINFO pti);


        public const int STATE_SYSTEM_INVISIBLE = 0x00008000;
        static readonly int GWL_EXSTYLE = -20;

        public const uint WS_EX_TOOLWINDOW = 0x00000080;
        public const uint WS_EX_APPWINDOW = 0x00040000;
        public const uint WS_VSCROLL = 0x00200000;

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        // private static extern IntPtr GetWindowLong(IntPtr hWnd, int nIndex);
        public static extern uint GetWindowLong(IntPtr hWnd, int nIndex);

        static bool IsAltTabWindow(IntPtr hwnd) {
            TITLEBARINFO ti = new TITLEBARINFO();
            IntPtr hwndTry, hwndWalk = IntPtr.Zero;

            if (!IsWindowVisible(hwnd))
                return false;

            hwndTry = GetAncestor(hwnd, GetAncestorFlags.GetRootOwner);
            while (hwndTry != hwndWalk) {
                hwndWalk = hwndTry;
                hwndTry = GetLastActivePopup(hwndWalk);
                if (IsWindowVisible(hwndTry))
                    break;
            }
            if (hwndWalk != hwnd)
                return false;

            /*
            // the following removes some task tray programs and "Program Manager"
            ti.cbSize = (uint)Marshal.SizeOf(ti);
            GetTitleBarInfo(hwnd, ref ti);
            if (ti.rgstate[0] == STATE_SYSTEM_INVISIBLE)
                return false;


            // Tool windows should not be displayed either, these do not appear in the
            // task bar.
            uint style = GetWindowLong(hwnd, GWL_EXSTYLE);
            if (style == WS_EX_TOOLWINDOW || style == WS_VSCROLL) {
                return false;
            }
               */

            return true;
        }


        [DllImport("User32.dll", EntryPoint = "FindWindow")]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool IsWindow(IntPtr hWnd);


        [DllImport("user32.dll", SetLastError = true)]
        static extern void SwitchToThisWindow(IntPtr hWnd, bool turnOn);

        [DllImport("user32.dll", SetLastError = true)]
        static extern IntPtr GetThreadDesktop(uint dwThreadId);

        [DllImport("user32.dll")]
        static extern bool SwitchDesktop(IntPtr hDesktop);

        [DllImport("user32.dll")]
        static extern int GetWindowThreadProcessId(IntPtr hWnd, out int processId);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool EnumChildWindows(IntPtr hwndParent, WNDENUMPROC lpEnumFunc, IntPtr lParam);

    }


}
