using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;
using System.Text.RegularExpressions;
using static WinEvents.UIExtractor;
using Sunny.UI.Win32;
using System.Net;
using static System.ComponentModel.Design.ObjectSelectorEditor;
using System.Collections;
using CefSharp.DevTools.DOM;

namespace WinEvents {

    public class TreeNode : ICloneable {
        public string src = "";
        public string id = "-1";

        public string type = "";
        public string name = "";
        public string text = "";
        public JObject description = null;

        public float top = -1;
        public float bottom = -1;
        public float left = -1;
        public float right = -1;

        public string img_path = "";

        public JObject origin_info = null;
        public JObject list = new JObject();

        public List<TreeNode> children = new List<TreeNode>();
        public TreeNode parent = null;

        public TreeNode prevSibling() {
            if (parent == null) return null;
            int index = index_in_parent() - 1;
            if (index < 0 || index >= parent.children.Count) return null;
            return parent.children[index];
        }

        public TreeNode nextSibling() {
            if (parent == null) return null;
            int index = index_in_parent() + 1;
            if (index < 0 || index >= parent.children.Count) return null;
            return parent.children[index];
        }

        public int index_in_parent() {
            return parent.children.IndexOf(this);
        }

        public bool equals(TreeNode another) {
            if (another == null) return false;

            if (this.id == another.id
                && this.type == another.type
                && this.name == another.name
                && this.text == another.text) {
                return true;
            }
            return false;
        }

        public JArray get_path_to_descendant(TreeNode descendant) {
            JArray path = new JArray();
            TreeNode child = descendant;
            while (child != null && !this.equals(child)) {
                JObject path_node = new JObject {
                        { "index", child.index_in_parent() },
                        { "type", child.type }
                    };
                path.Insert(0, path_node);
                child = child.parent;
            }
            return path;
        }

        public TreeNode from_path_to_child(JArray path) {
            TreeNode child = this;
            foreach (JObject path_node in path) {
                int index = path_node.Value<int>("index");
                if (index >= child.children.Count) return null;
                child = child.children[index];
                if (child.type != path_node.Value<string>("type")) return null;
            }
            return child;
        }

        public void print() {
            Console.WriteLine(get_string(true));
        }

        public string get_string(bool pos = false) {
            string descrption = "{}";
            if (this.description != null) {
                descrption = this.description.ToString(Formatting.None);
            }

            if (this.text.Length > 500) {
                this.text = this.text.Substring(500);
            }

            if (src == "chrome") {
                string ret = "<" + this.type
                + " id=\"" + this.id;

                if (this.text != "") {
                    ret += "\" text=\"" + this.text;
                }

                if (this.description.HasValues) {
                    ret += "\" info=\"" + descrption;
                }
                

                if (pos) {
                    ret += "\" left=\"" + this.left;
                    ret += "\" right=\"" + this.right;
                    ret += "\" top=\"" + this.top;
                    ret += "\" bottom=\"" + this.bottom;
                }

                ret += "\"/>";

                return ret;
            }

            return "<" + this.type
                + " id=\"" + this.id
                + "\" text=\"" + this.text
                + "\" name=\"" + this.name
                + "\" info=\"" + descrption
                //+ "\" left=\"" + this.left
                //+ "\" right=\"" + this.right
                //+ "\" top=\"" + this.top
                //+ "\" bottom=\"" + this.bottom
                + "\"/>";
        }

        public JObject json_object() {
            JObject element = new JObject {
                    { "src", this.src },
                    { "id", this.id },
                    { "type", this.type },
                    { "name", this.name },
                    { "text", this.text },
                    { "description", this.description },
                    { "img_path", this.img_path },
                    { "left", this.left },
                    { "right", this.right },
                    { "top", this.top },
                    { "bottom", this.bottom },
                    { "origin_info", this.origin_info },
                    { "list", this.list },
                };

            return element;
        }

        public JObject json_object_without_list() {
            JObject element = new JObject {
                    { "src", this.src },
                    { "id", this.id },
                    { "type", this.type },
                    { "name", this.name },
                    { "text", this.text },
                    { "description", this.description },
                    { "img_path", this.img_path },
                    { "left", this.left },
                    { "right", this.right },
                    { "top", this.top },
                    { "bottom", this.bottom },
                    { "origin_info", this.origin_info },
                    { "list", new JObject() },
                };

            return element;
        }

        public object Clone() {
            var node = (TreeNode)MemberwiseClone();
            return node;
        }

    }

    public class ElementTree {
        public TreeNode root = null;
        public TreeNode root_textonly = null;
        public List<TreeNode> elements = null;
        public List<TreeNode> elements_textonly = null;
        public JObject ui_raw = null;

        public ElementTree(TreeNode root, List<TreeNode> elements, JObject ui_raw, TreeNode root_textonly, List<TreeNode> elements_textonly) {
            this.root = root;
            this.elements = elements;
            this.ui_raw = ui_raw;
            this.root_textonly = root_textonly;
            this.elements_textonly = elements_textonly;
        }

        public void print() {
            //Console.WriteLine(" ================== print tree: ==================");
            print_tree_traverse(root);
        }

        public void print_textonly() {
            print_tree_traverse(root_textonly);
        }

        private void print_tree_traverse(TreeNode node, int depth = 0) {

            if (node == null)
                return;


            for (int i = 0; i < depth; i++) { Console.Write("\t"); }
            node.print();

            //if (node.children.Count > 0) { Console.WriteLine(); }


            foreach (TreeNode child in node.children) {
                print_tree_traverse(child, depth + 1);
            }

            /*
            if (node.children.Count > 0)
                for (int i = 0; i < depth; i++) { Console.Write("\t"); }

            Console.WriteLine("</" + node.type + ">");
            */
        }
    }


    public class UIExtractor {

        public List<JObject> op_list = null;
        public readonly List<JObject> ui_list = null;
        JsonWriter data_json = null;
        StreamWriter data_sw = null;
        List<JObject> data_list = null;

        public static string regexPattern = @"^[\s—·!:\$\(\)*+,-./:;<=>?@[\\\]^_`{|}~\u3000\uFF0C\u3002\uFF1F\uFF01\uFF1A\uFF1B\uFF08\uFF09\u201C\u201D\uE000-\uF8FF]+$";

        // 外部调用
        public UIExtractor(string _op_file_path, string _ui_file_path, string _data_file_path) {

            data_list = new List<JObject>();

            // from op path to op list
            JArray op_arr = (JArray)Utils.read_json(_op_file_path);
            List<JObject> op_list = new List<JObject>();
            foreach (JObject op in op_arr) {
                op_list.Add(op);
            }

            // from ui path to ui list
            JArray ui_arr = (JArray)Utils.read_json(_ui_file_path);
            var ui_dict = build_uitree_dict(ui_arr);

            // 遍历op
            int tail = 0;
            while (tail < op_list.Count) {
                JObject op = op_list[tail];
                JObject data = new JObject();
                Console.WriteLine("-------- " + (tail + 1).ToString() + "/" + op_list.Count + " " + op["type"].ToString());


                JObject param = (JObject)op["param"];

                // 有没有element
                List<JObject> element_list = new List<JObject>();
                if (param != null && param.ContainsKey("element") && param["element"] is JObject) {
                    element_list.Add((JObject)param["element"]);
                }
                if (param != null && param.ContainsKey("element_chrome") && param["element_chrome"] is JObject) {
                    element_list.Add((JObject)param["element_chrome"]);
                }
                if (param != null && param.ContainsKey("from_element") && param["from_element"] is JObject) {
                    element_list.Add((JObject)param["from_element"]);
                }
                if (param != null && param.ContainsKey("to_element") && param["to_element"] is JObject) {
                    element_list.Add((JObject)param["to_element"]);
                }



                // 找到下一个op对应的top_window
                JObject op_next = op_list[tail];
                /*
                if (tail < op_list.Count - 1) {
                    op_next = op_list[tail + 1];
                }
                
                if (op_next["type"].ToString() == Operation.WindowFocusChange.ToString()
                    || op["type"].ToString() == Operation.WindowFocusChange.ToString()
                    || op["type"].ToString() == Operation.WindowOpen.ToString()
                    || (op_next["top_window"]["process_name"].ToString() == "Chrome" && op["top_window"]["process_name"].ToString() != "Chrome")
                    || op["top_window"]["process_name"].ToString() == "Chrome") {
                    op_next = op_list[tail];
                }
                */
                JObject next_top_window = new JObject(op_next["top_window"] as JObject);
                string top_window_process = "";
                if (next_top_window != null) {
                    top_window_process = next_top_window["process_name"].ToString();
                }
                // 根据元素autoid确定窗口，针对直接点击另一个窗口的元素造成窗口切换的情况
                if (//top_window_process == "explorer"
                    element_list.Count > 0
                    && element_list[0].ContainsKey("autoids")
                    && (element_list[0]["autoids"] as JArray).Count > 0) {
                    JArray autoids = element_list[0]["autoids"] as JArray;
                    if (top_window_process != "explorer" || autoids[autoids.Count - 1]["classname"].ToString() != "#32769") {
                        next_top_window["title"] = autoids[autoids.Count - 1]["name"];
                        next_top_window["process_name"] = autoids[autoids.Count - 1]["process_name"];
                        next_top_window["autoids"] = new JArray() { autoids[autoids.Count - 1] };
                    }
                }


                // 找到上个op的event_index，从这里开始找ui
                JObject op_last = op_list[tail];
                if (tail > 0) {
                    op_last = op_list[tail - 1];
                }
                int last_event_index = op_last.Value<int>("event_index");

                // 找到op对应的ui
                JObject ui = get_uitree(last_event_index, next_top_window, ui_dict);
                Console.WriteLine($"try find uitree of event_index {op.Value<int>("event_index")} with process {next_top_window["process_name"]} {next_top_window["title"]}");
                if (ui != null) Console.WriteLine($"found uitree of index {ui["event_index"]}");


                // 找到op对应的图片
                int event_index = op.Value<int>("event_index");
                string cap_path = _op_file_path.Replace("_op.json", "_" + event_index + Utils.screenshot_suffix);
                if (!File.Exists(cap_path)) {
                    cap_path = "";
                }


                // 在ui中定位到element并记录信息；爬取list信息
                JArray elements = new JArray();

                ElementTree element_tree = ui2tree(ui, top_window_process);
                //if (element_tree != null) element_tree.print();
                foreach (JObject element in element_list) {
                    JObject element_full = element_info(element, element_tree, cap_path);

                    bool is_same = false;
                    foreach (JObject prev_element in elements) {
                        if (compare_element(prev_element, element_full)) {
                            is_same = true;
                            break;
                        }
                    }
                    if (!is_same) {
                        elements.Add(element_full);
                    }

                }

                //if (element_tree != null) element_tree.print();




                data.Add("src", op["src"]);
                data.Add("type", op["type"]);

                // 把next_top_window作为当前top_window
                if (next_top_window != null && next_top_window.ToString() != "") {
                    JObject top_window_new = new JObject();
                    if (next_top_window.ContainsKey("process_name")) {
                        top_window_new.Add("process_name", next_top_window["process_name"]);
                    } else {
                        top_window_new.Add("process_name", "");
                    }

                    if (next_top_window.ContainsKey("title")) {
                        top_window_new.Add("title", next_top_window["title"]);
                    } else {
                        top_window_new.Add("title", "");
                    }

                    if (next_top_window.ContainsKey("top_tab")) {
                        top_window_new.Add("top_tab", next_top_window["top_tab"]);
                    }
                    data.Add("top_window", top_window_new);
                } else {
                    // windowfocuschange 没有top_window
                }



                JObject param_new = new JObject();
                if (elements.HasValues) {
                    param_new["element"] = elements;
                }
                if (param != null && param.ContainsKey("text")) {
                    param_new["text"] = param["text"];
                }
                if (param != null && param.ContainsKey("keydata")) {
                    param_new["keydata"] = param["keydata"];
                }
                if (param != null && param.ContainsKey("url")) {
                    param_new["url"] = param["url"];
                }
                if (param != null && param.ContainsKey("from_x")) {
                    param_new["from_x"] = param["from_x"];
                    param_new["from_y"] = param["from_y"];
                    param_new["to_x"] = param["to_x"];
                    param_new["to_y"] = param["to_y"];
                }

                data.Add("param", param_new);




                data_list.Add(data);
                tail += 1;
            }



            // write
            data_sw = File.CreateText(_data_file_path);
            data_json = new JsonTextWriter(data_sw);
            data_json.Formatting = Formatting.Indented;
            data_json.WriteStartArray();
            for (int i = 0; i < op_list.Count; i++) {
                data_list[i].WriteTo(data_json);
                data_json.Flush();
            }
            data_json.WriteEndArray();
            data_sw.Close();
        }



        public static Dictionary<int, JObject> build_uitree_dict(JArray uitree) {
            var dic = new Dictionary<int, JObject>();
            foreach (JToken item in uitree.Children()) {
                JObject ui_item = item as JObject;
                if (ui_item.ContainsKey("event_index")) {
                    JObject uitree_item = ui_item.Value<JObject>("uitree");
                    if (!uitree_item.ContainsKey("event_index")) {
                        uitree_item.Add("event_index", ui_item.Value<int>("event_index"));
                    }

                    dic.Add(ui_item.Value<int>("event_index"), uitree_item);
                }
            }
            return dic;
        }






        // 处理UI为Tree结构，提取所有元素的description
        // 输入：UI；输出：UI中所有元素和信息
        public static ElementTree ui2tree(JObject ui_raw, string top_window_process, bool text_only=true) {
            if (ui_raw == null) return null;

            List<TreeNode> elements = new List<TreeNode>();
            List<TreeNode> elements_textonly = new List<TreeNode>();
            List<TreeNode> root_pairs = traverse_ui_tree(ui_raw, top_window_process, 0, null, new List<JObject>(), elements, elements_textonly, text_only);
            TreeNode root = root_pairs[0];//traverse_ui_tree(ui_raw, top_window_process, 0, null, new List<JObject>() , elements);
            TreeNode root_textonly = root_pairs[1];//traverse_ui_tree(ui_raw, top_window_process, 0, null, new List<JObject>(), elements_textonly, text_only: true);

            get_info_uitree(elements, top_window_process);

            // element_textonly补充description
            foreach (TreeNode element_textonly in elements_textonly) {
                string id = element_textonly.id;
                foreach (TreeNode element in elements) {
                    if (element.id == id) {
                        element_textonly.description = element.description;
                        break;
                    }
                }
            }

            ElementTree elementTree = new ElementTree(root, elements, ui_raw, root_textonly, elements_textonly);


            //elementTree.print_textonly();
            foreach (var element in elements_textonly) {
                //element.print();
            }
            //Console.WriteLine("\n=========================================");
            return elementTree;
        }

        // 遍历ui_raw原始数据，生成Tree结构
        public static List<TreeNode> traverse_ui_tree(JObject node, string top_window_process, int depth, JObject parent, List<JObject> parent_autoids, List<TreeNode> elements, List<TreeNode> elements_textonly, bool text_only=true) {
            JArray children = null;
            if (node.ContainsKey("children")) {
                children = (JArray)node["children"];
                if (!children.HasValues) {
                    children = null;
                }
            }
            List<JObject> autoids = new List<JObject>(parent_autoids);

            // parse node
            TreeNode element = null;
            TreeNode element_textonly = null;
            if (!node.ContainsKey("root_info") && node.ContainsKey("name")) {// win的叶子结点  && children == null
                string name = node["name"].ToString();
                string classname = node["classname"].ToString();
                string autoid = node["autoid"].ToString();
                string type = node["control_type"].ToString().Replace("ControlType.", "");
                string text = node["text"].ToString();
                float left = float.Parse(node["left"].ToString());
                float right = float.Parse(node["right"].ToString());
                float top = float.Parse(node["top"].ToString());
                float bottom = float.Parse(node["bottom"].ToString());
                float size = (right - left) * (bottom - top);
                bool has_pos = left >= 0 && right >= 0 && top >= 0 && bottom >= 0;
                float center_x = (left + right) / 2;
                float center_y = (top + bottom) / 2;

                JObject current_autoid = new JObject() {
                    { "name", name },
                    { "classname", classname },
                    { "autoid", autoid },
                    { "control_type", type },
                    { "text", text },
                };
                autoids.Insert(0, current_autoid);

                element = new TreeNode();

                element.src = "win";
                element.id = string.Join("+", (type + name + classname + autoid).Split(Path.GetInvalidFileNameChars())).Replace(":", "+");
                element.id = element.id.Substring(0, Math.Min(element.id.Length, 50));
                element.type = type;
                element.text = text;
                element.name = name;
                if (type == "DataItem" && autoid != "") element.name = autoid; // 对另一个版本的excel的单元格标号
                element.left = left;
                element.right = right;
                element.top = top;
                element.bottom = bottom;

                JObject origin_info = new JObject() {
                    { "autoids", new JArray(autoids) },
                };
                element.origin_info = origin_info;


                if (text_only && (name != "" || text != "")) { //(top_window_process == "EXCEL" && name != "" && text != "") || (top_window_process != "EXCEL" &&
                    //Console.WriteLine(depth + " | " + name + " | " + type + " | " + text);
                    element_textonly = new TreeNode();
                    element_textonly.src = element.src;
                    element_textonly.id = element.id;
                    element_textonly.type = element.type;
                    element_textonly.text = element.text;
                    element_textonly.name = element.name;
                    element_textonly.left = element.left;
                    element_textonly.right = element.right;
                    element_textonly.top = element.top;
                    element_textonly.bottom = element.bottom;
                    element_textonly.origin_info = new JObject(element.origin_info);

                }



            }

            if (node.ContainsKey("root_info")) { //web的所有结点
                string type = node["root_info"]["nodeName"].ToString();
                string id = "";
                if (((JObject)node["root_info"]).ContainsKey("id")) id = node["root_info"]["id"].ToString();
                string class_ = "";
                if (((JObject)node["root_info"]).ContainsKey("class")) class_ = node["root_info"]["class"].ToString();
                string name = "";
                if (((JObject)node["root_info"]).ContainsKey("name")) name = node["root_info"]["name"].ToString();
                if (((JObject)node["root_info"]).ContainsKey("href")) name = node["root_info"]["href"].ToString();
                string text = "";
                if (((JObject)node["root_info"]).ContainsKey("text")) text = node["root_info"]["text"].ToString();
                string xpath = node["root_info"]["XPath"].ToString();

                class_ = Regex.Replace(class_, @"\s+", " ");
                name = Regex.Replace(name, @"\s+", " ");
                text = Regex.Replace(text, @"\s+", " ");

                string text_trim = text.Replace("\n", "");
                text_trim = text_trim.Replace("\r", "");
                text_trim = text_trim.Replace(" ", "");
                text_trim = Regex.Replace(text_trim, @"\s+", "");




                float left = float.Parse(node["root_info"]["left"].ToString());
                float right = float.Parse(node["root_info"]["right"].ToString());
                float top = float.Parse(node["root_info"]["top"].ToString());
                float bottom = float.Parse(node["root_info"]["bottom"].ToString());
                float size = (right - left) * (bottom - top);
                bool has_pos = left >= 0 && right >= 0 && top >= 0 && bottom >= 0;
                float center_x = (left + right) / 2;
                float center_y = (top + bottom) / 2;


                // 如果元素的type是input或textarea，但是位置为0，则找到它的父级元素（可以视情况多找几级）
                // 如果父级元素不为0，则将父级元素的bb作为该元素的bb
                // 如果父级元素都是0，则无视该元素，不加入候选集
                // 由此可以得到所有的可视元素
                if ((type == "INPUT" || type == "TEXTAREA") && (int)size == 0 && parent != null) {
                    left = float.Parse(parent["root_info"]["left"].ToString());
                    right = float.Parse(parent["root_info"]["right"].ToString());
                    top = float.Parse(parent["root_info"]["top"].ToString());
                    bottom = float.Parse(parent["root_info"]["bottom"].ToString());
                    size = (right - left) * (bottom - top);
                    has_pos = left >= 0 && right >= 0 && top >= 0 && bottom >= 0;
                    center_x = (left + right) / 2;
                    center_y = (top + bottom) / 2;
                }

                element = new TreeNode();

                element.src = "chrome";
                element.id = string.Join("+", xpath.Split(Path.GetInvalidFileNameChars())).Replace(":", "+");
                element.id = element.id.Substring(0, Math.Min(element.id.Length, 100));
                element.type = type;
                element.text = text;
                element.name = name;
                element.left = left;
                element.right = right;
                element.top = top;
                element.bottom = bottom;
                JObject origin_info = new JObject() {
                    { "root_info", node["root_info"] },
                };
                element.origin_info = origin_info;


                //Console.WriteLine($"text: {text}, match: {Regex.IsMatch(text, regexPattern)}");
                if (text_only && size > 0 && has_pos && ((text_trim != "" && !Regex.IsMatch(text, regexPattern)) || type == "INPUT" || type == "TEXTAREA")) {
                    //Console.WriteLine(depth + " | " + type + " | " + name + " | " + text + " | " + xpath);

                    element_textonly = new TreeNode();
                    element_textonly.src = element.src;
                    element_textonly.id = element.id;
                    element_textonly.type = element.type;
                    element_textonly.text = element.text;
                    element_textonly.name = element.name;
                    element_textonly.left = element.left;
                    element_textonly.right = element.right;
                    element_textonly.top = element.top;
                    element_textonly.bottom = element.bottom;
                    element_textonly.origin_info = new JObject(element.origin_info);
                }


            }



            // DFS，删去不符合条件的元素节点，并保留剩下的结构关系
            if (element != null) {
                elements.Add(element);
            }
            if (text_only && element_textonly != null) {
                elements_textonly.Add(element_textonly);
            }
            if (children == null) return new List<TreeNode> { element, element_textonly };

            foreach (JToken child in children) {
                List<TreeNode> ret_child_pair = traverse_ui_tree((JObject)child, top_window_process, depth + 1, node, autoids, elements, elements_textonly);
                if (ret_child_pair[0] != null) {
                    if (element == null) {
                        element = new TreeNode();
                        element.type = "None";
                    }
                    element.children.Add(ret_child_pair[0]);
                }
                if (text_only && ret_child_pair[1] != null) {
                    if (element_textonly == null) {
                        element_textonly = new TreeNode();
                        element_textonly.type = "None";
                    }
                    element_textonly.children.Add(ret_child_pair[1]);
                }
            }


            // 删去多余的空枝干节点，保留最简单的结构关系
            if (text_only && element_textonly != null && element_textonly.children.Count == 1
                    && element_textonly.children.First().type == "None") {
                element_textonly.children = element_textonly.children.First().children;
            }

            // 添加parent节点信息
            if (element != null) {
                foreach (TreeNode child in element.children) {
                    child.parent = element;
                }
            }
            if (text_only && element_textonly != null) {
                foreach (TreeNode child in element_textonly.children) {
                    child.parent = element_textonly;
                }
            }

            return new List<TreeNode> { element, element_textonly };
        }

        // 对每个元素补充description信息
        private static void get_info_uitree(List<TreeNode> elements, string top_window_process) {
            foreach (TreeNode element in elements) {
                // 额外补充信息
                JObject description = new JObject();


                // 找邻近文本，包括前后sibling，parent，parent的前后sibling
                JArray text_around = new JArray();
                if (element.prevSibling() != null && element.prevSibling().text != "" && !Regex.IsMatch(element.prevSibling().text, regexPattern)) {
                    text_around.Add(element.prevSibling().text);
                }
                if (element.nextSibling() != null && element.nextSibling().text != "" && !Regex.IsMatch(element.nextSibling().text, regexPattern)) {
                    text_around.Add(element.nextSibling().text);
                }
                if (element.parent != null) {
                    if (element.parent.text != "" && !Regex.IsMatch(element.parent.text, regexPattern)) {
                        text_around.Add(element.parent.text);
                    }
                    if (element.parent.prevSibling() != null && element.parent.prevSibling().text != "" && !Regex.IsMatch(element.parent.prevSibling().text, regexPattern)) {
                        text_around.Add(element.parent.prevSibling().text);
                    }
                    if (element.parent.nextSibling() != null && element.parent.nextSibling().text != "" && !Regex.IsMatch(element.parent.nextSibling().text, regexPattern)) {
                        text_around.Add(element.parent.nextSibling().text);
                    }
                }
                // (如果是word/表格/explorer，不要相邻文本)
                if (text_around.HasValues && top_window_process != "WINWORD" && top_window_process != "EXCEL" && top_window_process != "explorer") {
                    description["text_around"] = text_around;
                }

                // 内嵌文本，包括所有子节点的text
                JArray text_inside = new JArray();
                if (element.children.Count > 0) {
                    foreach (var child in element.children) {
                        if (child.text != "" && !Regex.IsMatch(child.text, regexPattern)) {
                            text_inside.Add(child.text);
                        }
                    }
                }
                if (text_inside.HasValues) {
                    description["text_inside"] = text_inside;
                }


                // 如果是表格的内容项，找表头和相邻格子里的信息
                if (element.type == "DataItem") {
                    string grid_name = element.name;
                    string header_name = "";
                    string row_index = "";
                    string column_index = "";
                    Match match = Regex.Match(grid_name, @"([A-Za-z]+)(\d+)");
                    if (match.Success) {
                        column_index = match.Groups[1].Value;
                        row_index = match.Groups[2].Value;
                        if (row_index != "1") {// 如果是表格内容项（不是表头）
                            header_name = column_index + "1";

                            // 找到所有表头、同行内容
                            Dictionary<string, string> headers = new Dictionary<string, string>();
                            Dictionary<string, string> values = new Dictionary<string, string>();
                            foreach (TreeNode element_tmp in elements) {
                                if (grid_name == element_tmp.name) {
                                    continue;
                                }

                                // 找所有表头
                                if (element_tmp.name == header_name && element_tmp.text != "") {
                                    description["column_header"] = element_tmp.text;
                                } else {
                                    match = Regex.Match(element_tmp.name, $@"([A-Za-z]+)1$");
                                    string col = match.Groups[1].Value;
                                    if (match.Success) {
                                        headers[col] = element_tmp.text;
                                    }
                                }


                                // 找同行元素和它们的表头
                                match = Regex.Match(element_tmp.name, $@"([A-Za-z]+){row_index}$");
                                if (match.Success && element_tmp.text != "") {
                                    string col = match.Groups[1].Value;
                                    values[col] = element_tmp.text;
                                }
                            }

                            JObject other_properties = new JObject();
                            foreach (KeyValuePair<string, string> value in values) {
                                if (headers.ContainsKey(value.Key)) {
                                    string key = headers[value.Key];
                                    if (other_properties.ContainsKey(key)) {
                                        other_properties[key] = value.Value;
                                    } else {
                                        other_properties.Add(key, value.Value);
                                    }
                                }

                            }

                            if (other_properties.HasValues) {
                                description["other_properties"] = other_properties;
                            }
                        }
                    }
                }

                element.description = description;
            }
        }


        // 在Tree里找到element并输出element所有信息
        public static JObject element_info(JObject element, ElementTree elementTree, string cap_path = "") {
            TreeNode element_treenode = null;

            if (elementTree != null) {
                element_treenode = locate_element(element, elementTree.elements);

                if (element_treenode != null) {
                    Console.WriteLine("found element in uitree");
                    //element_treenode.print();
                    // 找到元素图像
                    if (cap_path != "" && (int)element_treenode.right - (int)element_treenode.left > 0
                                       && (int)element_treenode.bottom - (int)element_treenode.top > 0) {
                        element_treenode.img_path = cap_path;
                    }

                    // 提取该元素所在列表信息
                    element_treenode.list = extend_param_element_node(element_treenode, 100);

                    //Console.WriteLine(element_treenode.json_object());
                    return element_treenode.json_object();

                }
            }


            Console.WriteLine("element not found in uitree");
            //Console.WriteLine(element.ToString());
            //if (elementTree != null) elementTree.print();
            element_treenode = element_info_without_uitree(element);

            //Console.WriteLine(element_treenode.json_object());
            return element_treenode.json_object();
        }

        public static TreeNode element_info_without_uitree(JObject node) {
            TreeNode element_treenode = new TreeNode();
            if (!node.ContainsKey("XPath")) {// win

                if (node.ContainsKey("autoids") && node["autoids"] is JArray && ((JArray)node["autoids"]).Count > 0) {
                    JObject info = (JObject)node["autoids"][0];
                    string name = info["name"].ToString();
                    string classname = info["classname"].ToString();
                    string autoid = info["autoid"].ToString();
                    string type = info["control_type"].ToString().Replace("ControlType.", "");
                    string text = node["text"].ToString();
                    float left = float.Parse(info["left"].ToString());
                    float right = float.Parse(info["right"].ToString());
                    float top = float.Parse(info["top"].ToString());
                    float bottom = float.Parse(info["bottom"].ToString());

                    element_treenode.src = "win";
                    element_treenode.id = string.Join("+", (type + name + classname + autoid).Split(Path.GetInvalidFileNameChars())).Replace(":", "+");
                    element_treenode.id = element_treenode.id.Substring(0, Math.Min(element_treenode.id.Length, 50));
                    element_treenode.type = type;
                    element_treenode.text = text;
                    element_treenode.name = name;
                    if (type == "DataItem" && autoid != "") element_treenode.name = autoid; // 对另一个版本的excel的单元格标号
                    element_treenode.left = left;
                    element_treenode.right = right;
                    element_treenode.top = top;
                    element_treenode.bottom = bottom;
                    element_treenode.description = new JObject();

                    JObject origin_info = new JObject() {
                        { "autoids", node["autoids"] },
                    };
                    element_treenode.origin_info = origin_info;
                } else {
                    // invalid element
                }


            } else {
                string type = node["nodeName"].ToString();
                string id = "";
                if (node.ContainsKey("id")) id = node["id"].ToString();
                string class_ = "";
                if (node.ContainsKey("class")) class_ = node["class"].ToString();
                string name = "";
                if (node.ContainsKey("name")) name = node["name"].ToString();
                if (node.ContainsKey("href")) name = node["href"].ToString();
                string text = "";
                if (node.ContainsKey("text")) text = node["text"].ToString();
                string xpath = node["XPath"].ToString();

                class_ = Regex.Replace(class_, @"\s+", " ");
                name = Regex.Replace(name, @"\s+", " ");
                text = Regex.Replace(text, @"\s+", " ");

                string text_trim = text.Replace("\n", "");
                text_trim = text_trim.Replace("\r", "");
                text_trim = text_trim.Replace(" ", "");
                text_trim = Regex.Replace(text_trim, @"\s+", "");

                float left = float.Parse(node["left"].ToString());
                float right = float.Parse(node["right"].ToString());
                float top = float.Parse(node["top"].ToString());
                float bottom = float.Parse(node["bottom"].ToString());

                element_treenode.src = "chrome";
                element_treenode.id = string.Join("+", xpath.Split(Path.GetInvalidFileNameChars())).Replace(":", "+");
                element_treenode.id = element_treenode.id.Substring(0, Math.Min(element_treenode.id.Length, 50));
                element_treenode.type = type;
                element_treenode.text = text;
                element_treenode.name = name;
                element_treenode.left = left;
                element_treenode.right = right;
                element_treenode.top = top;
                element_treenode.bottom = bottom;
                element_treenode.description = new JObject();

                JObject origin_info = new JObject() {
                    { "root_info", node },
                };
                element_treenode.origin_info = origin_info;
            }
            return element_treenode;
        }


        // 在Tree里定位element
        public static TreeNode locate_element(JObject element, List<TreeNode> elements) {
            List<TreeNode> element_treenode = new List<TreeNode>();

            foreach (TreeNode element_tmp in elements) {
                if (element_tmp.origin_info.ContainsKey("root_info") && element.ContainsKey("XPath")) {
                    if (element_tmp.origin_info["root_info"]["XPath"].ToString() == element["XPath"].ToString()) {
                        element_treenode.Add(element_tmp);
                    }
                } else if (element_tmp.origin_info.ContainsKey("autoids")) {
                    if (compare_element(element, element_tmp)) {
                        element_treenode.Add(element_tmp);
                    }
                }
            }
            if (element_treenode.Count == 0) {
                return null;
            } else if (element_treenode.Count == 1) {
                return element_treenode[0];
            } else { // 找到了多个符合的
                Console.WriteLine("multiple element located");
                return element_treenode[0];
            }
        }


        // 比较原始数据表示的element和TreeNode表示的element是否相同
        public static bool compare_element(JObject element_obj, TreeNode element_node) {
            TreeNode node = element_node;
            if (element_obj != null && element_obj.ContainsKey("autoids") && element_obj["autoids"] != null
                && ((JArray)element_obj["autoids"]).Count > 0) {
                for (int i = 0; i < ((JArray)element_obj["autoids"]).Count; i++) {
                    if (node == null) return false;
                    if (node.origin_info["autoids"][0]["name"].ToString() != element_obj["autoids"][i]["name"].ToString()
                        || node.origin_info["autoids"][0]["classname"].ToString() != element_obj["autoids"][i]["classname"].ToString()
                        || node.origin_info["autoids"][0]["autoid"].ToString() != element_obj["autoids"][i]["autoid"].ToString()
                        || node.origin_info["autoids"][0]["control_type"].ToString().Replace("ControlType.", "") != element_obj["autoids"][i]["control_type"].ToString().Replace("ControlType.", "")) {
                        return false;
                    }
                    node = node.parent;
                }
                return true;
            }

            return false;
        }

        // 判断两个ElementData是否相同
        // element: {
        // "id": "Custom幻灯片 1",
        // "type": "Custom",
        // "name": "幻灯片 1",
        // "text": "",
        // "description":
        // "origin_info": {
        //      "autoids": [], // for win
        //      "origin_info": [] // for chrome
        //  }
        // "list": {}
        public static bool compare_element(JObject element1, JObject element2) {
            //Console.WriteLine("comparing " + element1.ToString() + element2);
            if (element1.Value<string>("src") != element2.Value<string>("src")) {
                return false;
            }
            if (element1.Value<string>("src") == "win") {
                JArray autoids1 = element1["origin_info"]["autoids"] as JArray;
                JArray autoids2 = element2["origin_info"]["autoids"] as JArray;
                if (autoids1.Count != autoids2.Count) return false;
                bool is_same = true;
                for (var i = 0; i < autoids1.Count; i++) {
                    if (autoids1[i]["name"].ToString() != autoids2[i]["name"].ToString()
                        || autoids1[i]["classname"].ToString() != autoids2[i]["classname"].ToString()
                        || autoids1[i]["autoid"].ToString() != autoids2[i]["autoid"].ToString()
                        || autoids1[i]["control_type"].ToString().Replace("ControlType.", "") != autoids2[i]["control_type"].ToString().Replace("ControlType.", "")) {
                        is_same = false;
                    }
                }
                return is_same;

            } else {
                if (element1["id"].ToString() == element2["id"].ToString()
                && element1["type"].ToString() == element2["type"].ToString()
                && element1["name"].ToString() == element2["name"].ToString()
                //&& element1["text"].ToString() == element2["text"].ToString()
                ) {
                    return true;
                }
            }
            return false;
        }


        // 找到op对应的ui
        public JObject get_uitree(int event_index, JObject top_window, Dictionary<int, JObject> ui_dict) {
            JObject res = null;
            if (ui_dict.Keys.Count == 0 || top_window == null) {
                return res;
            }

            string process_name = top_window["process_name"].ToString();

            /*
            // 如果是chrome，event_index与网页uitree一一对应
            if (process_name == "Chrome") {
                int index_chrome = event_index;
                while (index_chrome >= 0) {
                    if (ui_dict.ContainsKey(index_chrome)) {
                        return ui_dict[index_chrome];
                    }
                    index_chrome--;
                }
                return null;

            }
            */

            int limit_window = 50;
            int delta = 0;
            int flag = -1;
            int max_index = ui_dict.Keys.Max();
            int min_index = ui_dict.Keys.Min();
            if (event_index + limit_window < max_index) max_index = event_index + limit_window;
            if (event_index - limit_window > min_index) min_index = event_index - limit_window;

            //特判event_index>max_index
            if (event_index > max_index)
                event_index = max_index;
            if (event_index < min_index)
                event_index = min_index;
            int index = event_index;

            //先双向交错找
            while (index >= min_index && index <= max_index) {
                index = event_index + delta * flag;
                //找到了，返回uitree
                if (ui_dict.ContainsKey(index) && UITree.compare_window(ui_dict[index], top_window)) {
                    return ui_dict[index];
                }
                //否则改变序号，继续寻找
                if (flag == -1)
                    delta += 1;
                flag = flag * (-1);
            }

            //再单向找剩下的
            do {
                index = event_index + delta * flag;
                if (ui_dict.ContainsKey(index) && UITree.compare_window(ui_dict[index], top_window)) {
                    return ui_dict[index];

                }
                delta += 1;
            } while (index >= min_index && index <= max_index);

            Console.WriteLine("uitree not found");
            // 找不到返回null
            return res;
        }








        // ========================== 列表迭代 ==========================


        /// 判断两个list是否在同样的位置，存在这样的等差子数列：>=3个且包含第ele_index个元素
        public static bool check_arithmetic_progression(List<double> double_list1, List<double> double_list2, int ele_index) {
            return true; // 判断list的条件变宽松，去掉位置等差的要求
            if (double_list1 == null || double_list1.Count < 3 || double_list2 == null || double_list2.Count < 3)
                return false;
            //case1:与前两个元素形成等差
            if (ele_index > 1 && (double)double_list1[ele_index] - (double)double_list1[ele_index - 1] == (double)double_list1[ele_index - 1] - (double)double_list1[ele_index - 2]
                && (double)double_list2[ele_index] - (double)double_list2[ele_index - 1] == (double)double_list2[ele_index - 1] - (double)double_list2[ele_index - 2])
                return true;
            //case2:与前后两元素形成等差
            if (ele_index > 0 && ele_index < double_list1.Count - 1 && (double)double_list1[ele_index] - (double)double_list1[ele_index - 1] == (double)double_list1[ele_index + 1] - (double)double_list1[ele_index]
                && ele_index < double_list2.Count - 1 && (double)double_list2[ele_index] - (double)double_list2[ele_index - 1] == (double)double_list2[ele_index + 1] - (double)double_list2[ele_index])
                return true;
            //case3:与后两个元素形成等差
            if (ele_index < double_list1.Count - 2 && (double)double_list1[ele_index + 1] - (double)double_list1[ele_index] == (double)double_list1[ele_index + 2] - (double)double_list1[ele_index + 1]
                && ele_index < double_list2.Count - 2 && (double)double_list2[ele_index + 1] - (double)double_list2[ele_index] == (double)double_list2[ele_index + 2] - (double)double_list2[ele_index + 1])
                return true;
            return false;
        }

        public static List<Dictionary<string, object>> check_list_or_table_node(TreeNode element) {
            List<Dictionary<string, object>> check_res_list = new List<Dictionary<string, object>>();


            TreeNode current_layer_element = element;
            while (current_layer_element != null) {
                //双向找到所有符合要求的sibling，按原有顺序插入top/bottom/left/right_same_list
                List<TreeNode> top_same_list = new List<TreeNode>();
                List<TreeNode> bottom_same_list = new List<TreeNode>();
                List<TreeNode> left_same_list = new List<TreeNode>();
                List<TreeNode> right_same_list = new List<TreeNode>();
                top_same_list.Add(current_layer_element);
                bottom_same_list.Add(current_layer_element);
                left_same_list.Add(current_layer_element);
                right_same_list.Add(current_layer_element);

                TreeNode prev_element = current_layer_element.prevSibling();

                while (prev_element != null && prev_element.type == current_layer_element.type) {
                    if (prev_element.top == current_layer_element.top)
                        top_same_list.Insert(0, prev_element);
                    if (prev_element.bottom == current_layer_element.bottom)
                        bottom_same_list.Insert(0, prev_element);
                    if (prev_element.left == current_layer_element.left || current_layer_element.type == "TextRange")
                        left_same_list.Insert(0, prev_element);
                    if (prev_element.right == current_layer_element.right)
                        right_same_list.Insert(0, prev_element);
                    prev_element = prev_element.prevSibling();
                }

                TreeNode next_element = current_layer_element.nextSibling();
                while (next_element != null && next_element.type == current_layer_element.type) {
                    if (next_element.top == current_layer_element.top)
                        top_same_list.Add(next_element);
                    if (next_element.bottom == current_layer_element.bottom)
                        bottom_same_list.Add(next_element);
                    if (next_element.left == current_layer_element.left || current_layer_element.type == "TextRange")
                        left_same_list.Add(next_element);
                    if (next_element.right == current_layer_element.right)
                        right_same_list.Add(next_element);
                    next_element = next_element.nextSibling();
                }
                bool is_horizontal_list = false;
                bool is_vertical_list = false;
                //考察横向list
                //top
                if (top_same_list.Count >= 2) {
                    int cur_ele_index = top_same_list.IndexOf(current_layer_element);
                    //检查是否存在>=2个元素（包括cur_layer_ele）left.right等差
                    List<double> left_list = new List<double>();
                    List<double> right_list = new List<double>();
                    foreach (TreeNode ele in top_same_list) {
                        left_list.Add(ele.left);
                        right_list.Add(ele.right);
                    }
                    if (check_arithmetic_progression(left_list, right_list, cur_ele_index)) {
                        is_horizontal_list = true;
                    }
                }
                //bottom
                if (bottom_same_list.Count >= 2) {
                    int cur_ele_index = bottom_same_list.IndexOf(current_layer_element);
                    //检查是否存在>=2个元素（包括cur_layer_ele）left.right等差
                    List<double> left_list = new List<double>();
                    List<double> right_list = new List<double>();
                    foreach (TreeNode ele in bottom_same_list) {
                        left_list.Add(ele.left);
                        right_list.Add(ele.right);
                    }
                    if (check_arithmetic_progression(left_list, right_list, cur_ele_index)) {
                        is_horizontal_list = true;
                    }
                }
                //考察纵向list
                //left
                if (left_same_list.Count >= 2) {
                    int cur_ele_index = left_same_list.IndexOf(current_layer_element);
                    //检查是否存在>=2个元素（包括cur_layer_ele）top.bottom等差
                    List<double> top_list = new List<double>();
                    List<double> bottom_list = new List<double>();
                    foreach (TreeNode ele in left_same_list) {
                        top_list.Add(ele.top);
                        bottom_list.Add(ele.bottom);
                    }
                    if (check_arithmetic_progression(top_list, bottom_list, cur_ele_index)) {
                        is_vertical_list = true;
                    }
                }
                //right
                if (right_same_list.Count >= 2) {
                    int cur_ele_index = right_same_list.IndexOf(current_layer_element);
                    //检查是否存在>=2个元素（包括cur_layer_ele）top.bottom等差
                    List<double> top_list = new List<double>();
                    List<double> bottom_list = new List<double>();
                    foreach (TreeNode ele in right_same_list) {
                        top_list.Add(ele.top);
                        bottom_list.Add(ele.bottom);
                    }
                    if (check_arithmetic_progression(top_list, bottom_list, cur_ele_index)) {
                        is_vertical_list = true;
                    }
                }


                //最终判断
                string type = "none";
                List<TreeNode> horizontal_list = null;
                List<TreeNode> vertical_list = null;
                if (is_horizontal_list && is_vertical_list) {
                    type = "table";
                } else if (is_horizontal_list) {
                    type = "horizontal_list";
                } else if (is_vertical_list) {
                    type = "vertical_list";
                }

                if (is_horizontal_list) {
                    if (top_same_list.Count > 0) {
                        horizontal_list = top_same_list;
                    } else {
                        horizontal_list = bottom_same_list;
                    }
                }

                if (is_vertical_list) {
                    if (left_same_list.Count > 0) {
                        vertical_list = left_same_list;
                    } else {
                        vertical_list = right_same_list;
                    }
                }

                //写入最终结果
                Dictionary<string, object> new_res = new Dictionary<string, object> {
                    { "type", type },
                    { "horizontal_list", horizontal_list},
                    { "vertical_list", vertical_list  },
                };

                check_res_list.Add(new_res);

                current_layer_element = current_layer_element.parent;
            }
            return check_res_list;
        }


        public static JObject extend_param_element_node(TreeNode element, int min_iter_num) {
            if (element == null) return null;

            //Console.WriteLine("Extend Param: ");
            //element1.print();


            // 分别找到横向和纵向的最深的迭代列表
            JObject list = new JObject();
            JObject horizontal = null;
            JObject vertical = null;
            int horizontal_selected_cnt = 0;
            int vertical_selected_cnt = 0;
            int horizontal_successive_cnt = 0;
            int vertical_successive_cnt = 0;

            // 向上判断每一层祖先是否可迭代
            List<Dictionary<string, object>> check_res_list1 = check_list_or_table_node(element);

            // i: 往上的层级
            for (int i = 0; i < check_res_list1.Count; i++) {
                string direction_type = check_res_list1[i]["type"].ToString();
                //Console.WriteLine(direction_type);
                List<TreeNode> horizontal_list = check_res_list1[i]["horizontal_list"] as List<TreeNode>;
                List<TreeNode> vertical_list = check_res_list1[i]["vertical_list"] as List<TreeNode>;
                if (direction_type != "none") {
                    // 找最深可迭代元素(DIN)，并找到parent和从din到该element的path
                    // parent-din-..path..-element1
                    TreeNode din = element;
                    for (int j = 0; j < i; j++) {
                        if (din == null) { break; }
                        din = din.parent;
                    }
                    if (din == null) { continue; }

                    TreeNode parent = din.parent;
                    if (parent == null) { continue; }
                    JArray path = din.get_path_to_descendant(element);
                    int index = din.index_in_parent();

                    if (horizontal_list != null) {

                        JArray siblings = new JArray();
                        bool stop_select = false;
                        foreach (TreeNode din_sibling in horizontal_list) {

                            string selected = "true";
                            if (stop_select) selected = "false";
                            // 找index，默认向下或向右迭代，即选择index_sibling > index的
                            int index_sibling = din_sibling.index_in_parent();
                            TreeNode sibling_node = din_sibling.from_path_to_child(path);
                            if (sibling_node == null) {
                                continue;
                            }
                            if (index_sibling <= index) {
                                selected = "false";
                            } else {
                                horizontal_successive_cnt += 1;
                                // 默认选择text不为空的元素进行迭代
                                if (sibling_node.text == "" && !(sibling_node.description.ContainsKey("column_header")
                                                                && sibling_node.description.ContainsKey("other_properties"))) {
                                    stop_select = true;
                                    selected = "false";
                                }
                            }

                            if (selected == "true") horizontal_selected_cnt += 1;

                            JObject sibling = new JObject() {
                                { "index", index_sibling },
                                { "selected", selected },
                                { "element", sibling_node.json_object_without_list() },
                            };
                            siblings.Add(sibling);
                        }


                        if (siblings.Count > 1) {
                            horizontal = new JObject() {
                                { "parent", parent.json_object() },
                                { "index", index },
                                { "path", path },
                                { "siblings", siblings }
                            };
                        }


                    }


                    if (vertical_list != null) {

                        JArray siblings = new JArray();
                        bool stop_select = false;
                        foreach (TreeNode din_sibling in vertical_list) {

                            string selected = "true";
                            if (stop_select) selected = "false";
                            // 找index，默认向下或向右迭代，即选择index_sibling > index的
                            int index_sibling = din_sibling.index_in_parent();
                            TreeNode sibling_node = din_sibling.from_path_to_child(path);
                            if (sibling_node == null) {
                                continue;
                            }

                            if (index_sibling <= index) {
                                selected = "false";
                            } else {
                                vertical_successive_cnt += 1;
                                // 默认选择text不为空或description有的元素进行迭代
                                if (sibling_node.text == "" && !(sibling_node.description.ContainsKey("column_header")
                                                                && sibling_node.description.ContainsKey("other_properties"))) {
                                    stop_select = true;
                                    selected = "false";
                                }
                            }

                            if (selected == "true") vertical_selected_cnt += 1;


                            JObject sibling = new JObject() {
                                { "index", index_sibling },
                                { "selected", selected },
                                { "element", sibling_node.json_object_without_list() },
                            };
                            siblings.Add(sibling);
                        }


                        if (siblings.Count > 1) {
                            vertical = new JObject() {
                                { "parent", parent.json_object() },
                                { "index", index },
                                { "path", path },
                                { "siblings", siblings }
                            };
                        }
                    }

                }

                // 横纵都有则结束
                if (horizontal != null && vertical != null) break;
            }

            if (horizontal_successive_cnt == 0) {
                horizontal = null;
            }
            if (vertical_successive_cnt == 0) {
                vertical = null;
            }

            if (vertical != null) {
                list.Add("vertical", vertical);
            }
            if (horizontal != null) {
                list.Add("horizontal", horizontal);
            }

            // 默认选择sibling更多的方向
            if (vertical != null || horizontal != null) {
                if (vertical == null) {
                    list.Add("direction", "horizontal");
                } else if (horizontal == null) {
                    list.Add("direction", "vertical");
                } else {
                    if (vertical_selected_cnt >= horizontal_selected_cnt) {
                        list.Add("direction", "vertical");
                    } else {
                        list.Add("direction", "horizontal");
                    }
                }
            }

            return list;
        }


    }
}
