namespace WinEvents
{
    partial class Form1_Main
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows 窗体设计器生成的代码

        /// <summary>
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1_Main));
            this.tableLayoutPanel8 = new System.Windows.Forms.TableLayoutPanel();
            this.tableLayoutPanel9 = new System.Windows.Forms.TableLayoutPanel();
            this.btnUnInstall = new System.Windows.Forms.Button();
            this.btnInstallHook = new System.Windows.Forms.Button();
            this.label_process = new System.Windows.Forms.Label();
            this.button_loop = new System.Windows.Forms.Button();
            this.button_repo = new System.Windows.Forms.Button();
            this.tableLayoutPanel3 = new System.Windows.Forms.TableLayoutPanel();
            this.textBox_auto = new System.Windows.Forms.TextBox();
            this.button_auto_pause = new System.Windows.Forms.Button();
            this.button_auto_skip = new System.Windows.Forms.Button();
            this.button_auto_stop = new System.Windows.Forms.Button();
            this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
            this.button_loop_trigger = new System.Windows.Forms.Button();
            this.label_loop_info = new System.Windows.Forms.Label();
            this.tableLayoutPanel8.SuspendLayout();
            this.tableLayoutPanel9.SuspendLayout();
            this.tableLayoutPanel3.SuspendLayout();
            this.tableLayoutPanel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // tableLayoutPanel8
            // 
            this.tableLayoutPanel8.ColumnCount = 1;
            this.tableLayoutPanel8.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel8.Controls.Add(this.tableLayoutPanel9, 0, 0);
            this.tableLayoutPanel8.Controls.Add(this.tableLayoutPanel3, 0, 2);
            this.tableLayoutPanel8.Controls.Add(this.tableLayoutPanel1, 0, 1);
            this.tableLayoutPanel8.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel8.Location = new System.Drawing.Point(0, 0);
            this.tableLayoutPanel8.Name = "tableLayoutPanel8";
            this.tableLayoutPanel8.RowCount = 3;
            this.tableLayoutPanel8.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel8.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 0F));
            this.tableLayoutPanel8.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 0F));
            this.tableLayoutPanel8.Size = new System.Drawing.Size(397, 78);
            this.tableLayoutPanel8.TabIndex = 7;
            // 
            // tableLayoutPanel9
            // 
            this.tableLayoutPanel9.ColumnCount = 5;
            this.tableLayoutPanel9.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 18F));
            this.tableLayoutPanel9.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 18F));
            this.tableLayoutPanel9.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 18F));
            this.tableLayoutPanel9.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 18F));
            this.tableLayoutPanel9.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 28F));
            this.tableLayoutPanel9.Controls.Add(this.btnUnInstall, 1, 0);
            this.tableLayoutPanel9.Controls.Add(this.btnInstallHook, 0, 0);
            this.tableLayoutPanel9.Controls.Add(this.label_process, 4, 0);
            this.tableLayoutPanel9.Controls.Add(this.button_loop, 2, 0);
            this.tableLayoutPanel9.Controls.Add(this.button_repo, 3, 0);
            this.tableLayoutPanel9.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel9.Location = new System.Drawing.Point(3, 3);
            this.tableLayoutPanel9.Name = "tableLayoutPanel9";
            this.tableLayoutPanel9.RowCount = 1;
            this.tableLayoutPanel9.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel9.Size = new System.Drawing.Size(391, 72);
            this.tableLayoutPanel9.TabIndex = 0;
            // 
            // btnUnInstall
            // 
            this.btnUnInstall.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.btnUnInstall.AutoEllipsis = true;
            this.btnUnInstall.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("btnUnInstall.BackgroundImage")));
            this.btnUnInstall.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.btnUnInstall.Font = new System.Drawing.Font("Microsoft YaHei", 18F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel, ((byte)(134)));
            this.btnUnInstall.Location = new System.Drawing.Point(85, 16);
            this.btnUnInstall.Name = "btnUnInstall";
            this.btnUnInstall.Size = new System.Drawing.Size(40, 40);
            this.btnUnInstall.TabIndex = 3;
            this.btnUnInstall.UseVisualStyleBackColor = true;
            this.btnUnInstall.Click += new System.EventHandler(this.btnUnInstall_Click);
            // 
            // btnInstallHook
            // 
            this.btnInstallHook.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.btnInstallHook.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("btnInstallHook.BackgroundImage")));
            this.btnInstallHook.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.btnInstallHook.Font = new System.Drawing.Font("Microsoft YaHei", 18F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel, ((byte)(134)));
            this.btnInstallHook.Location = new System.Drawing.Point(15, 16);
            this.btnInstallHook.Name = "btnInstallHook";
            this.btnInstallHook.Size = new System.Drawing.Size(40, 40);
            this.btnInstallHook.TabIndex = 0;
            this.btnInstallHook.UseVisualStyleBackColor = true;
            this.btnInstallHook.Click += new System.EventHandler(this.btnInstallHook_Click);
            // 
            // label_process
            // 
            this.label_process.AutoSize = true;
            this.label_process.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label_process.Font = new System.Drawing.Font("Microsoft YaHei", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label_process.Location = new System.Drawing.Point(283, 0);
            this.label_process.Name = "label_process";
            this.label_process.Size = new System.Drawing.Size(105, 72);
            this.label_process.TabIndex = 6;
            this.label_process.Text = "app";
            this.label_process.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // button_loop
            // 
            this.button_loop.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.button_loop.AutoEllipsis = true;
            this.button_loop.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("button_loop.BackgroundImage")));
            this.button_loop.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.button_loop.Font = new System.Drawing.Font("Microsoft YaHei", 13.8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel, ((byte)(134)));
            this.button_loop.Location = new System.Drawing.Point(155, 16);
            this.button_loop.Name = "button_loop";
            this.button_loop.Size = new System.Drawing.Size(40, 40);
            this.button_loop.TabIndex = 5;
            this.button_loop.UseVisualStyleBackColor = true;
            this.button_loop.Click += new System.EventHandler(this.button_loop_Click);
            // 
            // button_repo
            // 
            this.button_repo.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.button_repo.AutoEllipsis = true;
            this.button_repo.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("button_repo.BackgroundImage")));
            this.button_repo.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.button_repo.Font = new System.Drawing.Font("Microsoft YaHei", 13.8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel, ((byte)(134)));
            this.button_repo.Location = new System.Drawing.Point(225, 16);
            this.button_repo.Name = "button_repo";
            this.button_repo.Size = new System.Drawing.Size(40, 40);
            this.button_repo.TabIndex = 7;
            this.button_repo.UseVisualStyleBackColor = true;
            this.button_repo.Click += new System.EventHandler(this.button_repo_Click);
            // 
            // tableLayoutPanel3
            // 
            this.tableLayoutPanel3.ColumnCount = 4;
            this.tableLayoutPanel3.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 39.05579F));
            this.tableLayoutPanel3.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20.60086F));
            this.tableLayoutPanel3.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.tableLayoutPanel3.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.tableLayoutPanel3.Controls.Add(this.textBox_auto, 0, 0);
            this.tableLayoutPanel3.Controls.Add(this.button_auto_pause, 1, 0);
            this.tableLayoutPanel3.Controls.Add(this.button_auto_skip, 3, 0);
            this.tableLayoutPanel3.Controls.Add(this.button_auto_stop, 2, 0);
            this.tableLayoutPanel3.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel3.Location = new System.Drawing.Point(3, 81);
            this.tableLayoutPanel3.Name = "tableLayoutPanel3";
            this.tableLayoutPanel3.RowCount = 1;
            this.tableLayoutPanel3.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel3.Size = new System.Drawing.Size(391, 1);
            this.tableLayoutPanel3.TabIndex = 1;
            this.tableLayoutPanel3.Visible = false;
            // 
            // textBox_auto
            // 
            this.textBox_auto.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.textBox_auto.Cursor = System.Windows.Forms.Cursors.Arrow;
            this.textBox_auto.Font = new System.Drawing.Font("Microsoft YaHei Light", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.textBox_auto.Location = new System.Drawing.Point(3, 3);
            this.textBox_auto.Name = "textBox_auto";
            this.textBox_auto.ReadOnly = true;
            this.textBox_auto.Size = new System.Drawing.Size(147, 23);
            this.textBox_auto.TabIndex = 2;
            this.textBox_auto.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // button_auto_pause
            // 
            this.button_auto_pause.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.button_auto_pause.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("button_auto_pause.BackgroundImage")));
            this.button_auto_pause.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.button_auto_pause.Location = new System.Drawing.Point(178, 3);
            this.button_auto_pause.Name = "button_auto_pause";
            this.button_auto_pause.Size = new System.Drawing.Size(30, 1);
            this.button_auto_pause.TabIndex = 0;
            this.button_auto_pause.UseVisualStyleBackColor = true;
            this.button_auto_pause.Click += new System.EventHandler(this.button_auto_pause_Click);
            // 
            // button_auto_skip
            // 
            this.button_auto_skip.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.button_auto_skip.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("button_auto_skip.BackgroundImage")));
            this.button_auto_skip.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.button_auto_skip.Location = new System.Drawing.Point(336, 3);
            this.button_auto_skip.Name = "button_auto_skip";
            this.button_auto_skip.Size = new System.Drawing.Size(30, 1);
            this.button_auto_skip.TabIndex = 1;
            this.button_auto_skip.UseVisualStyleBackColor = true;
            this.button_auto_skip.Click += new System.EventHandler(this.button_auto_skip_Click);
            // 
            // button_auto_stop
            // 
            this.button_auto_stop.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.button_auto_stop.BackgroundImage = global::WinEvents.Properties.Resources.image_stop;
            this.button_auto_stop.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.button_auto_stop.Location = new System.Drawing.Point(257, 3);
            this.button_auto_stop.Name = "button_auto_stop";
            this.button_auto_stop.Size = new System.Drawing.Size(30, 1);
            this.button_auto_stop.TabIndex = 3;
            this.button_auto_stop.UseVisualStyleBackColor = true;
            this.button_auto_stop.Click += new System.EventHandler(this.button_auto_stop_Click);
            // 
            // tableLayoutPanel1
            // 
            this.tableLayoutPanel1.ColumnCount = 2;
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 68.63469F));
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 31.36531F));
            this.tableLayoutPanel1.Controls.Add(this.button_loop_trigger, 1, 0);
            this.tableLayoutPanel1.Controls.Add(this.label_loop_info, 0, 0);
            this.tableLayoutPanel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel1.Location = new System.Drawing.Point(3, 81);
            this.tableLayoutPanel1.Name = "tableLayoutPanel1";
            this.tableLayoutPanel1.RowCount = 1;
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel1.Size = new System.Drawing.Size(391, 1);
            this.tableLayoutPanel1.TabIndex = 2;
            this.tableLayoutPanel1.Visible = false;
            // 
            // button_loop_trigger
            // 
            this.button_loop_trigger.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.button_loop_trigger.AutoEllipsis = true;
            this.button_loop_trigger.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("button_loop_trigger.BackgroundImage")));
            this.button_loop_trigger.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.button_loop_trigger.Font = new System.Drawing.Font("Microsoft YaHei", 13.8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel, ((byte)(134)));
            this.button_loop_trigger.Location = new System.Drawing.Point(313, 3);
            this.button_loop_trigger.Name = "button_loop_trigger";
            this.button_loop_trigger.Size = new System.Drawing.Size(32, 1);
            this.button_loop_trigger.TabIndex = 6;
            this.button_loop_trigger.UseVisualStyleBackColor = true;
            this.button_loop_trigger.Click += new System.EventHandler(this.button_loop_trigger_Click);
            // 
            // label_loop_info
            // 
            this.label_loop_info.AutoSize = true;
            this.label_loop_info.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.label_loop_info.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label_loop_info.Font = new System.Drawing.Font("Microsoft YaHei", 10.8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label_loop_info.Location = new System.Drawing.Point(3, 0);
            this.label_loop_info.Name = "label_loop_info";
            this.label_loop_info.Size = new System.Drawing.Size(262, 1);
            this.label_loop_info.TabIndex = 0;
            this.label_loop_info.Text = "未检测到循环";
            this.label_loop_info.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // Form1_Main
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(12F, 25F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.MintCream;
            this.ClientSize = new System.Drawing.Size(397, 78);
            this.Controls.Add(this.tableLayoutPanel8);
            this.Font = new System.Drawing.Font("Microsoft YaHei", 13.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.ForeColor = System.Drawing.SystemColors.ControlText;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(13);
            this.Name = "Form1_Main";
            this.Text = "TaskMind";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.Form1_FormClosing);
            this.Load += new System.EventHandler(this.Form1_Load);
            this.Paint += new System.Windows.Forms.PaintEventHandler(this.Form1_Paint);
            this.tableLayoutPanel8.ResumeLayout(false);
            this.tableLayoutPanel9.ResumeLayout(false);
            this.tableLayoutPanel9.PerformLayout();
            this.tableLayoutPanel3.ResumeLayout(false);
            this.tableLayoutPanel3.PerformLayout();
            this.tableLayoutPanel1.ResumeLayout(false);
            this.tableLayoutPanel1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
        private System.Windows.Forms.Button button_loop;
        private System.Windows.Forms.Button btnUnInstall;
        private System.Windows.Forms.Button btnInstallHook;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel8;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel9;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel3;
        private System.Windows.Forms.Button button_auto_pause;
        private System.Windows.Forms.Button button_auto_skip;
        private System.Windows.Forms.TextBox textBox_auto;
        private System.Windows.Forms.Button button_auto_stop;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel1;
        private System.Windows.Forms.Label label_loop_info;
        private System.Windows.Forms.Button button_loop_trigger;
        private System.Windows.Forms.Label label_process;
        private System.Windows.Forms.Button button_repo;
    }
}

