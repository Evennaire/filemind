using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Forms;
using Emgu.CV;
using Emgu.CV.Structure;
using Emgu.CV.CvEnum;
using System.IO;
using Sunny.UI.Win32;

namespace WinEvents {
    public class UITree {
        /// ======================================= off-line =======================================

        public static string get_suffix(string ele_text) {
            //用.分割字符串，返回最后一个
            string[] words = ele_text.Split('.');
            //case1: 没有后缀
            if(words.Length == 1) {
                return "";
            }
            //case2:有后缀
            return words[words.Length - 1];
        }

        /// 比较两个topwindow（标题，内容）是否相同，用于在窗口中重新找到元素
        public static bool compare_window(JObject uitree, JObject top_window) {
            if (uitree.ContainsKey("type") && uitree["type"].ToString() == "dom" && top_window["process_name"].ToString() == "Chrome") {
                return true;
            }
            //数据不全，返回false
            if (top_window == null || top_window["autoids"] == null || top_window["autoids"].ToString() == "[]" || top_window["autoids"][0] == null || uitree == null || uitree.ToString() == "{}" || uitree["children"] == null || uitree["children"].ToString() == "[]")
                return false;
            if (uitree["type"].ToString() != "accessibility") return false;
            //name、classname、control_type如果非空，就要进行比较
            //只要存在一次比较不相等，就返回false
            if (top_window["autoids"][0]["name"].ToString() != "" && uitree.ContainsKey("name") && uitree["name"] != null && uitree["name"].ToString() != "") {
                if (top_window["autoids"][0]["name"].ToString() != uitree["name"].ToString()) {
                    return false;
                }

            }
            if (top_window["autoids"][0]["classname"].ToString() != "" && uitree.ContainsKey("classname") && uitree["classname"] != null && uitree["classname"].ToString() != "") {
                if (top_window["autoids"][0]["classname"].ToString() != uitree["classname"].ToString()) {
                    return false;
                }
            }
            if (top_window["autoids"][0]["autoid"].ToString() != "" && uitree.ContainsKey("autoid") && uitree["autoid"] != null && uitree["autoid"].ToString() != "") {
                if (top_window["autoids"][0]["autoid"].ToString() != uitree["autoid"].ToString()) {
                    return false;
                }
            }


            // todo:判断excel的sheet，sheet不同，window也不同
            string sheet_name = top_window["sheet"].ToString();
            string uitree_sheet = UITree.get_sheet(uitree);
            if ((sheet_name != "" && uitree_sheet != "") && sheet_name != uitree_sheet) {
                return false;
            }

            //否则返回true
            return true;
        }


        public static JArray getAutoIds(JObject element, JObject root) {
            //TryGetCurrentProperty; while? if-break
            JArray autoids = new JArray();
            try {
                string autoid ="";
                string name = "";
                string classname = "";
                string controltype = "";
                if(element !=null){
                    autoid = element["autoid"].ToString();
                    name = element["name"].ToString();
                    classname = element["classname"].ToString();
                    controltype = element["control_type"].ToString();
                }

                while (autoid != "" || name != "" || classname != "") {
                    //if (autoid == null && name == null) break;
                    JObject temp = new JObject();
                    temp.Add("autoid", autoid);
                    temp.Add("name", name);
                    temp.Add("classname", classname);
                    temp.Add("control_type", controltype);
                    //Console.WriteLine("{0}, {1}",temp["autoid"].ToString(), temp["name"].ToString());
                    autoids.Add(temp);


                    // 如果是window下的，则只记录到window层
                    if (controltype == ControlType.Window.ProgrammaticName.ToString()) {
                        break;
                    }
                    element = get_parent(element);
                    if (element != null) {
                        autoid = element["autoid"].ToString();
                        name = element["name"].ToString();
                        classname = element["classname"].ToString();
                        controltype = element["control_type"].ToString();
                    } else {
                        break;
                    }
                }
            } catch { return new JArray(); }
            return autoids;
        }


        public static JObject tryFindElementByAutoIds(JArray autoids, JObject uitree_root) {
            JObject x = uitree_root;

            int max_len = 5;
            bool is_root = true;
            for (int i = autoids.Count() - 1; i >= 0; i--) {
                if (i < autoids.Count() - 1) {
                    max_len = 1;
                    is_root = false;
                }
                JObject element = (JObject)autoids[i];
                //找同时符合name、autoid、classname的
                JObject y = null;
                Task findall = Task.Run(() => {
                    y = FindTreeViewDescendants(x, 1, element["name"].ToString(), element["autoid"].ToString(), element["classname"].ToString(), max_len, is_root);
                });
                TimeSpan ts = TimeSpan.FromMilliseconds(3000);
                if (findall.Wait(ts) == true && y != null) {
                    x = y;
                    continue;
                }
                //如果前几级元素没找到，继续找下一级
                //如果最后一级元素没有找到，就视作查找失败
                //v,if(i==0)
                x = null;
                break;
            }
            return x;
        }

        public static JObject tryFindDOMElementByXPath(string XPath, JObject uitree_dom) {
            string query = "$..[?(@.root_info.XPath == '" + XPath +"')]";
            JToken[] elements = uitree_dom.SelectTokens(query).ToArray();
            if (elements.Length > 0) {
                JObject element = (JObject)elements[0];
                return element;
            }
            return null;
        }

        private static JObject FindTreeViewDescendants(JObject rootElement, int treeviewIndex, string target_name, string target_autoid, string target_classname, int max_depth, bool is_root = false) {
            if (rootElement == null)
                return null;
            //三个条件都为空时
            if (target_name == "" && target_autoid == "" && target_classname == "")
                return null;
            //Console.WriteLine(treeviewIndex + " " + rootElement.Current.Name);
            if (is_root) {
                try {
                    bool flag = true;
                    if (target_name != "") {
                        if (target_name != rootElement["name"].ToString()) {
                            flag = false;
                        }
                    }
                    if (target_autoid != "") {
                        if (target_autoid != rootElement["autoid"].ToString()) {
                            flag = false;
                        }
                    }
                    if (target_classname != "") {
                        if (target_classname != rootElement["classname"].ToString()) {
                            flag = false;
                        }
                    }
                    if (flag)
                        return rootElement;

                } catch { }
            }


            if (treeviewIndex > max_depth) { // 规定最大查找深度
                return null;
            }

            JObject elementNode = get_fisrt_child(rootElement);

            while (elementNode != null) {
                try {
                    //Console.WriteLine(treeviewIndex + " " + elementNode.Current.Name);
                    bool flag = true;
                    if (target_name != "") {
                        if (target_name != elementNode["name"].ToString()) {
                            flag = false;
                        }
                    }
                    if(target_autoid != ""){
                         if (target_autoid != elementNode["autoid"].ToString()) {
                               flag = false;
                         }
                    }
                    if (target_classname != "") {
                        if (target_classname != elementNode["classname"].ToString()) {
                            flag = false;
                        }
                    }
                    if (flag)
                        return elementNode;

                } catch { }

                var res = FindTreeViewDescendants(elementNode, treeviewIndex + 1, target_name, target_autoid, target_classname, max_depth);
                if (res != null) {
                    return res;
                }
                elementNode = get_next_sibling(elementNode);
            }
            return null;
        }



        public static JObject get_parent(JObject element) {
            if(element == null) return null;
            JObject parent = null;
            try {
                parent = (JObject)element.Parent.Parent.Parent; //element.Ancestors().OfType<JObject>().FirstOrDefault();
            } catch (NullReferenceException _) {
                parent = null;
            } catch (InvalidCastException _) { /// Jarray cannot convert to Jobject
                parent = null;
            }catch { }
            return parent;
            
        }

        public static JObject get_fisrt_child(JObject element) {
            JArray children = (JArray)element["children"];
            if (children == null || children.Count == 0) return null;
            return (JObject)children[0];
        }

        public static JObject get_last_child(JObject element) {
            JArray children = (JArray)element["children"];
            if (children.Count == 0) return null;
            return (JObject)children[children.Count - 1];
        }

        public static JObject get_next_sibling(JObject element) {
            if (element == null) return null;
            return (JObject)element.Next;
        }

        public static JObject get_previous_sibling(JObject element) {
            if (element == null) return null;
            return (JObject)element.Previous;
        }

        ///向右一共找n个兄弟节点
        public static JObject get_next_n_sibling(JObject element, int n) {
            if (element == null) return null;
            while(n > 0 && element != null){
                element= get_next_sibling(element);
                n -= 1;
            }
            return element;
        }

        public static bool equals(JObject ele1, JObject ele2) {
            if (ele1 == null || ele2 == null) return false;
            if (!ele1.HasValues || !ele2.HasValues) return false;
            //Console.WriteLine(ele1);
            //Console.WriteLine(ele2);
            if (ele1.ContainsKey("autoid") && ele2.ContainsKey("autoid")) { //ele1["type"].ToString() ==
                if (ele1["name"].ToString() != ele2["name"].ToString()) {
                    return false;
                }
                if (ele1["classname"].ToString() != ele2["classname"].ToString()) {
                    return false;
                }
                if (ele1["autoid"].ToString() != ele2["autoid"].ToString()) {
                    return false;
                }
                if (ele1["control_type"].ToString() != ele2["control_type"].ToString()) {
                    return false;
                }
            } else if (ele1.ContainsKey("nodeName") && ele2.ContainsKey("nodeName")) { //ele1["type"].ToString() == ""
                foreach (JProperty property in ele1.Properties()) {
                    if (!ele2.ContainsKey(property.Name) || ele2[property.Name].ToString() != property.Value.ToString()) return false;
                }
            } else {
                return false;
            }
            
            return true;
        }


        /// <summary>
        /// 找到从ancestor到descendant的路径（已经是UITree的element）
        /// </summary>
        /// <param name="descendant"></param>
        /// <param name="ancestor"></param>
        /// <returns></returns>
        public static JArray get_path(JObject descendant, JObject ancestor) {
            JArray path = new JArray();
            JObject child = descendant;
            while ((!UITree.equals(child, ancestor)) && child != null) {
                int cnt = 0;
                var previousSibling = UITree.get_previous_sibling(child);//TreeWalker.ControlViewWalker.GetPreviousSibling(child);
                while (previousSibling != null) {
                    previousSibling = UITree.get_previous_sibling(previousSibling);//TreeWalker.ControlViewWalker.GetPreviousSibling(previousSibling);
                    cnt++;
                }
                JObject path_node = new JObject();
                path_node.Add("index", cnt);
                path_node.Add("control_type", child["control_type"].ToString());
                path.Insert(0, path_node);
                child = UITree.get_parent(child);//TreeWalker.ControlViewWalker.GetParent(child);
            }
            return path;
        }


        public static string get_sheet(JObject uitree) {
            if (uitree.ContainsKey("classname") && uitree["classname"].ToString() != "XLMAIN") return "";
            var sheet_children = uitree.SelectToken("$.children[?(@.classname == 'XLDESK')].children[?(@.classname == 'ExcelGrid')].children"); 
            if (sheet_children == null) {
                return "";
            }
            JArray sheets = (JArray)sheet_children;
            foreach (JObject sheet in sheets) {
                if (sheet["classname"].ToString() != "ExcelBookTabControl"
                    && ((JObject)sheet).ContainsKey("children")
                    && ((JArray)sheet["children"]).Count > 0) {
                    return sheet["autoid"].ToString();
                }
            }
            return "";
        }


        public static void highlight(JObject element, JObject root, string color = "red") {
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
                g.DrawRectangle(b, new Rectangle((int)element["left"], (int)element["top"], ((int)element["right"] - (int)element["left"]), (int)element["bottom"] - (int)element["top"]));

                g.Dispose();
                ReleaseDC(IntPtr.Zero, desktopPtr);
            } catch { }
        }


        public static string capture_screen(string task_token, int id=-1) {
            Screen s = Screen.PrimaryScreen;
            Rectangle r = s.Bounds;
            int iWidth = r.Width;
            int iHeight = r.Height;

            string id_str; if (id == -1) id_str = Guid.NewGuid().ToString(); else id_str = id.ToString();
            string path = Path.Combine(Utils.log_dir, task_token, Utils.screenshot_prefix + task_token + "_" + id_str + Utils.screenshot_suffix);

            using (Bitmap img = new Bitmap(iWidth, iHeight)) {
                Graphics g = Graphics.FromImage(img);
                g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighSpeed;
                try {
                    g.CopyFromScreen(new Point(0, 0), new Point(0, 0), new Size(iWidth, iHeight));
                } catch { }
                

                //Console.WriteLine(path);
                using (var img_t = new Bitmap(img)) {
                    img_t.Save(path);
                }
                
            }

            return path;
        }



        public static string compare_screen(int id1, int id2) {
            string path1 = Utils.log_dir + Utils.screenshot_prefix + id1 + Utils.screenshot_suffix;
            string path2 = Utils.log_dir + Utils.screenshot_prefix + id2 + Utils.screenshot_suffix;
            string path = Utils.log_dir + Utils.screenshot_diff_prefix + id1.ToString() + "_" + id2.ToString() + Utils.screenshot_suffix;


            using (Image<Bgr, Byte> img1 = new Image<Bgr, byte>(path1).PyrDown().PyrDown()) {
                using (Image<Bgr, Byte> img2 = new Image<Bgr, byte>(path2).PyrDown().PyrDown()) {
                    Image<Bgr, Byte> img_diff = img1.AbsDiff(img2);
                    int Threshold = 60;
                    img_diff = img_diff.ThresholdBinary(new Bgr(Threshold, Threshold, Threshold), new Bgr(255, 255, 255));
                    img_diff.Save(path);
                }
            }
           
            return path;
        }

        /// <summary>
        /// 比较差异图的某一局部是否非全黑（黑色表示相同）
        /// </summary>
        /// <param name="diff_path"></param>
        /// <param name="left"></param>
        /// <param name="right"></param>
        /// <param name="top"></param>
        /// <param name="bottom"></param>
        /// <returns></returns>
        public static bool is_diff(string diff_path, int left, int right, int top, int bottom) {
            
            //Image<Bgr, Byte> diff_img = new Image<Bgr, byte>(diff_path);
            //CvInvoke.Rectangle(diff_img, new Rectangle(left, top, right-left, bottom-top), new MCvScalar(225, 225, 0), 5, LineType.FourConnected);
            //diff_img.Save(diff_path);
            //Image<Bgr, Byte> diff_img = new Image<Bgr, byte>(diff_path);
            Image<Bgr, Byte> diff_img = new Image<Bgr, byte>(diff_path).PyrDown().PyrDown();
            left /= 16;
            right /= 16;
            top /= 16;
            bottom /= 16;//TODO:确认元素
            if (left < 0) left = 0;
            if (top < 0) top = 0;
            if (right > diff_img.Width) right = diff_img.Width;
            if (bottom > diff_img.Height) bottom = diff_img.Height;
            //System.Diagnostics.Debug.WriteLine("isdiff value:"+ left.ToString() + " " + top.ToString() + " " + right.ToString() + " " + bottom.ToString());
            double all_cnt = (bottom - top) * (right - left);
           
            if (all_cnt < 0) return false;

            //System.Diagnostics.Debug.WriteLine("all_cnt" + all_cnt.ToString());
            double black_cnt = 0;
            for (int i = top; i < bottom; i++) {
                for (int j = left; j < right; j++) {
                    Bgr pixel = diff_img[i, j];
                    if (pixel.Blue < 1 && pixel.Red < 1 && pixel.Green < 1) {
                        black_cnt += 1;
                    }
                }
            }

            // 相同的占超过百分之threshold以上返回相同
            double same = black_cnt / all_cnt;
            double threshold = 0.9;
            //System.Diagnostics.Debug.Write("same:" + same);
            //Console.WriteLine(black_cnt);
            //Console.WriteLine("same:" + same);
            if (same > threshold) return false;

            return true;

        }




        [DllImport("User32.dll")]
        public static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("User32.dll")]
        public static extern void ReleaseDC(IntPtr hwnd, IntPtr dc);

    }
}
