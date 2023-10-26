using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Runtime.InteropServices;
using System.Drawing;

using UIAutomationClient;

using Newtonsoft.Json.Linq;


namespace WinEvents {

    class IUIElement {

        /// <summary>
        /// 获取当前鼠标位置的元素
        /// </summary>
        public IUIAutomationElement getElementFromCursor(int x, int y) {
            CursorPoint cp = new CursorPoint(x, y);
            GetPhysicalCursorPos(ref cp);
            //System.Windows.Point point = new System.Windows.Point(cp.X, cp.Y);
            IUIAutomationElement element = null;
            tagPOINT p = new tagPOINT();
            p.x = cp.X;
            p.y = cp.Y;
            try {
                CUIAutomation cui = new CUIAutomation();
                element = cui.ElementFromPoint(p);
            } catch (COMException) {
                return null;
            } catch (TimeoutException) {
                return null;
            } catch (Exception) {
                return null;
            }

            return element;
        }

        /// <summary>
        /// 获取当前鼠标位置的元素的内容
        /// </summary>
        /// <returns></returns>
        public bool getElementInfoFromCursor(int x, int y, JObject element_obj) {
            IUIAutomationElement element = getElementFromCursor(x, y);
            if (element == null) return false;

            element_obj.RemoveAll();
            element_obj.Add("text", "");
            if (element_obj["text"].ToString() == "ERROR!") return false;
            string path = null;
            if (path != null) element_obj.Add("path", path);
            else element_obj.Add("path", "");
            element_obj.Add("type", "");
            element_obj.Add("autoids", getAutoIds(element));
            if (element_obj["autoids"].Count() > 0 && (element_obj["autoids"][0]["autoid"].ToString() == "ThreadWaitDialogWindow" ||
                                                       element_obj["autoids"][0]["autoid"].ToString() == "ThreadedWaitDialogWindow")) return false;
            //Console.WriteLine("click! x = " + x.ToString() + ", y = " + y.ToString() + ", ele = " + element_obj["text"].ToString());

            Console.WriteLine(element_obj["autoids"].ToString());

            IntPtr desktopPtr = GetDC(IntPtr.Zero);
            Graphics g = Graphics.FromHdc(desktopPtr);

            Pen b = new Pen(Color.Red, 1);
            g.DrawRectangle(b, new Rectangle((int)element.CurrentBoundingRectangle.left, (int)element.CurrentBoundingRectangle.top, 
                                            (int)(element.CurrentBoundingRectangle.right - element.CurrentBoundingRectangle.right), 
                                            (int)(element.CurrentBoundingRectangle.bottom - element.CurrentBoundingRectangle.top)));

            g.Dispose();
            ReleaseDC(IntPtr.Zero, desktopPtr);

            return true;
        }


        /// <summary>
        /// 得到元素的AutomationId和Name
        /// </summary>
        /// <param name="element"></param>
        /// <returns></returns>
        public JArray getAutoIds(IUIAutomationElement element) {
            //TryGetCurrentProperty; while? if-break
            JArray autoids = new JArray();
            try {
                string autoid = element.CurrentAutomationId;
                string name = element.CurrentName;
                string classname = element.CurrentClassName;

                while (autoid != "" || name != "") {
                    //if (autoid == null && name == null) break;
                    JObject temp = new JObject();
                    temp.Add("autoid", autoid);
                    temp.Add("name", name);
                    temp.Add("classname", classname);
                    //Console.WriteLine("{0}, {1}",temp["autoid"].ToString(), temp["name"].ToString());
                    autoids.Add(temp);
                    CUIAutomation cui = new CUIAutomation();
                    IUIAutomationTreeWalker walker = cui.ControlViewWalker;
                    element = walker.GetParentElement(element);
                    if (element != null) {
                        autoid = element.CurrentAutomationId;
                        name = element.CurrentName;
                    } else {
                        break;
                    }
                }
                return autoids;
            } catch {
                return autoids;
            }
        }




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
    }
}
