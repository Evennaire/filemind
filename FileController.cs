using Microsoft.Office.Interop.Excel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Excel = Microsoft.Office.Interop.Excel;
using Word = Microsoft.Office.Interop.Word;

namespace WinEvents {
    public delegate void FileEventHandlerCallback(string action, string path1, string path2="");

    internal class FileController {


        static public string get_current_filepath() {
            string current_filepath = "";
            string process = UIController.get_process();
            if (process == "EXCEL") {
                current_filepath = get_excel();
            } else if (process == "WINWORD") {
                current_filepath = get_word();
            }
            //Console.WriteLine(current_filepath);
            return current_filepath;
        }
        

        static public string get_excel() {
            string filePath = "";
            try {
                Excel.Application excelApp = Marshal.GetActiveObject("Excel.Application") as Excel.Application;//new Excel.Application();

                // 获取当前活动的工作簿
                Excel.Workbook activeWorkbook = excelApp.ActiveWorkbook;



                if (activeWorkbook != null) {
                    // 获取工作簿的完整路径
                    filePath = activeWorkbook.FullName;

                    //Console.WriteLine("当前打开的Excel文件路径: " + filePath);
                } else {
                    //Console.WriteLine("没有打开的Excel工作簿。");
                }
                // 释放资源
                if (activeWorkbook != null) Marshal.ReleaseComObject(activeWorkbook);
                if (excelApp != null) Marshal.ReleaseComObject(excelApp);

            } catch { }
            return filePath;
        }


        static public string get_word() {
            string filePath = "";
            try {
                Word.Application wordApp = Marshal.GetActiveObject("Word.Application") as Word.Application;
                Word.Document activeDocument = wordApp.ActiveDocument;

                if (activeDocument != null) {
                    filePath = activeDocument.FullName;
                }

                if (activeDocument != null) Marshal.ReleaseComObject(activeDocument);
                if (wordApp != null) Marshal.ReleaseComObject(wordApp);

            } catch { }
            return filePath;
        }



    }



    public class FileWatcherManager {
        public event FileEventHandlerCallback FileEventCallback;
        List<FileSystemWatcher> watchers = new List<FileSystemWatcher>();

        public void start_watch() {
            List<string> pathsToMonitor = new List<string>
                {
                    @"D:\projects\filecopilot-任务空间"
                };

            foreach (var path in pathsToMonitor) {
                // 创建 FileSystemWatcher 实例
                FileSystemWatcher watcher = new FileSystemWatcher(path);
                watcher.IncludeSubdirectories = true;

                watcher.EnableRaisingEvents = true;
                watcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.CreationTime;
                watcher.Created += OnFileCreated;
                watcher.Deleted += OnFileDeleted;
                watcher.Renamed += OnFileRenamed;

                // 将 FileSystemWatcher 实例添加到列表中
                watchers.Add(watcher);

                Console.WriteLine($"开始监视目录：{path}");
            }
        }

        public void stop_watch() {
            // 停止监视并释放资源
            foreach (var watcher in watchers) {
                watcher.EnableRaisingEvents = false;
                watcher.Dispose();
            }
        }


        private void OnFileCreated(object sender, FileSystemEventArgs e) {
            if (e.Name.ToLower().EndsWith(".tmp") || Path.GetFileName(e.Name).StartsWith("~$")) {
                return;
            }
            if (!e.Name.Contains(".") && File.GetAttributes(e.FullPath) != FileAttributes.Directory) {
                return;
            }

            // 不监视文件夹的创建
            if (File.GetAttributes(e.FullPath) == FileAttributes.Directory) {
                return;
            }
            //Console.WriteLine($"Create, {e.FullPath}");
            FileEventCallback?.Invoke("Create", e.FullPath);
        }

        private void OnFileDeleted(object sender, FileSystemEventArgs e) {
            if (e.Name.ToLower().EndsWith(".tmp") || Path.GetFileName(e.Name).StartsWith("~$")) {
                return;
            }
            //Console.WriteLine($"Delete, {e.FullPath}");
            FileEventCallback?.Invoke("Delete", e.FullPath);
            // todo: 对于文件夹的删除，需要在数据里删除所有该文件夹下的文件
        }

        private void OnFileRenamed(object sender, RenamedEventArgs e) {
            if (e.OldName.ToLower().EndsWith(".tmp") || Path.GetFileName(e.OldName).StartsWith("~$")
                || e.Name.ToLower().EndsWith(".tmp") || Path.GetFileName(e.Name).StartsWith("~$")) {
                return;
            }
            if (!e.OldName.Contains(".") && e.Name.Contains(".")) {
                return;
            }
            //Console.WriteLine($"Rename, {e.OldFullPath}, {e.FullPath}");
            FileEventCallback?.Invoke("Rename", e.OldFullPath, e.FullPath);
            // todo: 对于文件夹的更改，需要在数据里修改所有该文件夹下的文件路径信息
        }

    }

}
