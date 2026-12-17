
using System.Reflection;
using System.Windows.Forms;

namespace BSManager
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.notifyIcon1 = new System.Windows.Forms.NotifyIcon(this.components);
            this.contextMenuStrip1 = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.toolStripMenuItemBS = new System.Windows.Forms.ToolStripMenuItem();
            this.ToolStripMenuItemDisco = new System.Windows.Forms.ToolStripMenuItem();
            this.AutoControlToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.WakeUpNowToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.StandbyNowToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.RetryFailedToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.toolStripSeparatorBS = new System.Windows.Forms.ToolStripSeparator();
            this.hMDToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.ToolStripMenuItemHmd = new System.Windows.Forms.ToolStripMenuItem();
            this.toolStripRunAtStartup = new System.Windows.Forms.ToolStripMenuItem();
            this.RuntimeToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.OpenXRToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.toolStripMenuItem4 = new System.Windows.Forms.ToolStripMenuItem();
            this.bSManagerVersionToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.toolStripDebugLog = new System.Windows.Forms.ToolStripMenuItem();
            this.OpenLogFolderToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.SteamVR_LH_ToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.SteamVR_DB_ToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.Pimax_LH_ToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.Pimax_DB_ToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.documentationToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.licenseToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.createDesktopShortcutToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.quitToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.disableProgressToastToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.contextMenuStrip1.SuspendLayout();
            this.SuspendLayout();
            // 
            // notifyIcon1
            // 
            this.notifyIcon1.BalloonTipText = "BSManager";
            this.notifyIcon1.BalloonTipTitle = "BSManager";
            this.notifyIcon1.ContextMenuStrip = this.contextMenuStrip1;
            this.notifyIcon1.Icon = global::BSManager.BSManagerRes.bsmanager_off;
            this.notifyIcon1.Text = "BSManager";
            this.notifyIcon1.Visible = true;
            // 
            // contextMenuStrip1
            // 
            this.contextMenuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.toolStripMenuItemBS,
            this.hMDToolStripMenuItem,
            this.toolStripRunAtStartup,
            this.RuntimeToolStripMenuItem,
            this.OpenXRToolStripMenuItem,
            this.toolStripMenuItem4,
            this.quitToolStripMenuItem});
            this.contextMenuStrip1.Name = "contextMenuStrip1";
            this.contextMenuStrip1.Size = new System.Drawing.Size(181, 180);
            // 
            // toolStripMenuItemBS
            // 
            this.toolStripMenuItemBS.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.AutoControlToolStripMenuItem,
            this.WakeUpNowToolStripMenuItem,
            this.StandbyNowToolStripMenuItem,
            this.RetryFailedToolStripMenuItem,
            this.toolStripSeparatorBS,
            this.ToolStripMenuItemDisco});
            this.toolStripMenuItemBS.Name = "toolStripMenuItemBS";
            this.toolStripMenuItemBS.Size = new System.Drawing.Size(180, 22);
            this.toolStripMenuItemBS.Text = "Base Stations";
            // 
            // ToolStripMenuItemDisco
            // 
            this.ToolStripMenuItemDisco.Name = "ToolStripMenuItemDisco";
            this.ToolStripMenuItemDisco.Size = new System.Drawing.Size(144, 22);
            this.ToolStripMenuItemDisco.Text = "Discovered: 0";
            // 
            // AutoControlToolStripMenuItem
            // 
            this.AutoControlToolStripMenuItem.Checked = true;
            this.AutoControlToolStripMenuItem.CheckState = System.Windows.Forms.CheckState.Checked;
            this.AutoControlToolStripMenuItem.Name = "AutoControlToolStripMenuItem";
            this.AutoControlToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.AutoControlToolStripMenuItem.Text = "Follow HMD";
            this.AutoControlToolStripMenuItem.ToolTipText = "Wake up and put to sleep the Base Stations with the headset; uncheck to control them only by hand";
            this.AutoControlToolStripMenuItem.Click += new System.EventHandler(this.AutoControlToolStripMenuItem_Click);
            // 
            // WakeUpNowToolStripMenuItem
            // 
            this.WakeUpNowToolStripMenuItem.Name = "WakeUpNowToolStripMenuItem";
            this.WakeUpNowToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.WakeUpNowToolStripMenuItem.Text = "Wake up now";
            this.WakeUpNowToolStripMenuItem.ToolTipText = "Wake up all the Base Stations and stop following the HMD";
            this.WakeUpNowToolStripMenuItem.Click += new System.EventHandler(this.WakeUpNowToolStripMenuItem_Click);
            // 
            // StandbyNowToolStripMenuItem
            // 
            this.StandbyNowToolStripMenuItem.Name = "StandbyNowToolStripMenuItem";
            this.StandbyNowToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.StandbyNowToolStripMenuItem.Text = "Standby now";
            this.StandbyNowToolStripMenuItem.ToolTipText = "Put all the Base Stations to sleep and stop following the HMD";
            this.StandbyNowToolStripMenuItem.Click += new System.EventHandler(this.StandbyNowToolStripMenuItem_Click);
            // 
            // RetryFailedToolStripMenuItem
            // 
            this.RetryFailedToolStripMenuItem.Enabled = false;
            this.RetryFailedToolStripMenuItem.Name = "RetryFailedToolStripMenuItem";
            this.RetryFailedToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.RetryFailedToolStripMenuItem.Text = "Retry failed Base Stations";
            this.RetryFailedToolStripMenuItem.ToolTipText = "Try again the Base Stations that stopped retrying after too many errors";
            this.RetryFailedToolStripMenuItem.Click += new System.EventHandler(this.RetryFailedToolStripMenuItem_Click);
            // 
            // toolStripSeparatorBS
            // 
            this.toolStripSeparatorBS.Name = "toolStripSeparatorBS";
            this.toolStripSeparatorBS.Size = new System.Drawing.Size(177, 6);
            // 
            // hMDToolStripMenuItem
            // 
            this.hMDToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.ToolStripMenuItemHmd});
            this.hMDToolStripMenuItem.Name = "hMDToolStripMenuItem";
            this.hMDToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.hMDToolStripMenuItem.Text = "HMD";
            // 
            // ToolStripMenuItemHmd
            // 
            this.ToolStripMenuItemHmd.Name = "ToolStripMenuItemHmd";
            this.ToolStripMenuItemHmd.Size = new System.Drawing.Size(95, 22);
            this.ToolStripMenuItemHmd.Text = "OFF";
            // 
            // toolStripRunAtStartup
            // 
            this.toolStripRunAtStartup.Name = "toolStripRunAtStartup";
            this.toolStripRunAtStartup.Size = new System.Drawing.Size(180, 22);
            this.toolStripRunAtStartup.Text = "Run at Startup";
            this.toolStripRunAtStartup.Click += new System.EventHandler(this.toolStripRunAtStartup_Click);
            // 
            // RuntimeToolStripMenuItem
            // 
            this.RuntimeToolStripMenuItem.Name = "RuntimeToolStripMenuItem";
            this.RuntimeToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.RuntimeToolStripMenuItem.Text = "Manage Runtime";
            this.RuntimeToolStripMenuItem.Click += new System.EventHandler(this.RuntimeToolStripMenuItem_Click);
            // 
            // OpenXRToolStripMenuItem
            // 
            this.OpenXRToolStripMenuItem.Name = "OpenXRToolStripMenuItem";
            this.OpenXRToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.OpenXRToolStripMenuItem.Text = "OpenXR to SteamVR";
            this.OpenXRToolStripMenuItem.ToolTipText = "Make SteamVR the OpenXR runtime while the headset is on, restore the previous one when it goes off (needs administrator)";
            this.OpenXRToolStripMenuItem.Click += new System.EventHandler(this.OpenXRToolStripMenuItem_Click);
            // 
            // toolStripMenuItem4
            // 
            this.toolStripMenuItem4.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.bSManagerVersionToolStripMenuItem,
            this.disableProgressToastToolStripMenuItem,
            this.toolStripDebugLog,
            this.OpenLogFolderToolStripMenuItem,
            this.SteamVR_LH_ToolStripMenuItem,
            this.Pimax_LH_ToolStripMenuItem,
            this.documentationToolStripMenuItem,
            this.licenseToolStripMenuItem,
            this.createDesktopShortcutToolStripMenuItem});
            this.toolStripMenuItem4.Name = "toolStripMenuItem4";
            this.toolStripMenuItem4.Size = new System.Drawing.Size(180, 22);
            this.toolStripMenuItem4.Text = "Help and Info";
            // 
            // bSManagerVersionToolStripMenuItem
            // 
            this.bSManagerVersionToolStripMenuItem.Name = "bSManagerVersionToolStripMenuItem";
            this.bSManagerVersionToolStripMenuItem.Size = new System.Drawing.Size(200, 22);
            this.bSManagerVersionToolStripMenuItem.Text = "BSManager Version";
            // 
            // toolStripDebugLog
            // 
            this.toolStripDebugLog.Name = "toolStripDebugLog";
            this.toolStripDebugLog.Size = new System.Drawing.Size(200, 22);
            this.toolStripDebugLog.Text = "Debug Log";
            this.toolStripDebugLog.Click += new System.EventHandler(this.toolStripDebugLog_Click);
            // 
            // OpenLogFolderToolStripMenuItem
            // 
            this.OpenLogFolderToolStripMenuItem.Name = "OpenLogFolderToolStripMenuItem";
            this.OpenLogFolderToolStripMenuItem.Size = new System.Drawing.Size(200, 22);
            this.OpenLogFolderToolStripMenuItem.Text = "Open Log Folder";
            this.OpenLogFolderToolStripMenuItem.Click += new System.EventHandler(this.OpenLogFolderToolStripMenuItem_Click);
            // 
            // SteamVR_LH_ToolStripMenuItem
            // 
            this.SteamVR_LH_ToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.SteamVR_DB_ToolStripMenuItem});
            this.SteamVR_LH_ToolStripMenuItem.Name = "SteamVR_LH_ToolStripMenuItem";
            this.SteamVR_LH_ToolStripMenuItem.Size = new System.Drawing.Size(200, 22);
            this.SteamVR_LH_ToolStripMenuItem.Text = "SteamVR LH DB";
            // 
            // SteamVR_DB_ToolStripMenuItem
            // 
            this.SteamVR_DB_ToolStripMenuItem.Name = "SteamVR_DB_ToolStripMenuItem";
            this.SteamVR_DB_ToolStripMenuItem.Size = new System.Drawing.Size(96, 22);
            this.SteamVR_DB_ToolStripMenuItem.Text = "N/D";
            // 
            // Pimax_LH_ToolStripMenuItem
            // 
            this.Pimax_LH_ToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.Pimax_DB_ToolStripMenuItem});
            this.Pimax_LH_ToolStripMenuItem.Name = "Pimax_LH_ToolStripMenuItem";
            this.Pimax_LH_ToolStripMenuItem.Size = new System.Drawing.Size(200, 22);
            this.Pimax_LH_ToolStripMenuItem.Text = "Pimax LH DB";
            // 
            // Pimax_DB_ToolStripMenuItem
            // 
            this.Pimax_DB_ToolStripMenuItem.Name = "Pimax_DB_ToolStripMenuItem";
            this.Pimax_DB_ToolStripMenuItem.Size = new System.Drawing.Size(96, 22);
            this.Pimax_DB_ToolStripMenuItem.Text = "N/D";
            // 
            // documentationToolStripMenuItem
            // 
            this.documentationToolStripMenuItem.Name = "documentationToolStripMenuItem";
            this.documentationToolStripMenuItem.Size = new System.Drawing.Size(200, 22);
            this.documentationToolStripMenuItem.Text = "Documentation";
            this.documentationToolStripMenuItem.Click += new System.EventHandler(this.documentationToolStripMenuItem_Click);
            // 
            // licenseToolStripMenuItem
            // 
            this.licenseToolStripMenuItem.Name = "licenseToolStripMenuItem";
            this.licenseToolStripMenuItem.Size = new System.Drawing.Size(200, 22);
            this.licenseToolStripMenuItem.Text = "License";
            this.licenseToolStripMenuItem.Click += new System.EventHandler(this.licenseToolStripMenuItem_Click);
            // 
            // createDesktopShortcutToolStripMenuItem
            // 
            this.createDesktopShortcutToolStripMenuItem.Name = "createDesktopShortcutToolStripMenuItem";
            this.createDesktopShortcutToolStripMenuItem.Size = new System.Drawing.Size(200, 22);
            this.createDesktopShortcutToolStripMenuItem.Text = "Create desktop shortcut";
            this.createDesktopShortcutToolStripMenuItem.Click += new System.EventHandler(this.createDesktopShortcutToolStripMenuItem_Click);
            // 
            // quitToolStripMenuItem
            // 
            this.quitToolStripMenuItem.Name = "quitToolStripMenuItem";
            this.quitToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.quitToolStripMenuItem.Text = "Quit";
            this.quitToolStripMenuItem.Click += new System.EventHandler(this.quitToolStripMenuItem_Click);
            // 
            // disableProgressToastToolStripMenuItem
            // 
            this.disableProgressToastToolStripMenuItem.Name = "disableProgressToastToolStripMenuItem";
            this.disableProgressToastToolStripMenuItem.Size = new System.Drawing.Size(200, 22);
            this.disableProgressToastToolStripMenuItem.Text = "Disable Progress Toast";
            this.disableProgressToastToolStripMenuItem.Click += new System.EventHandler(this.disableProgressToastToolStripMenuItem_Click);
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(800, 450);
            this.Icon = global::BSManager.BSManagerRes.bsmanager_off;
            this.Name = "Form1";
            this.Text = "BSManager";
            this.WindowState = System.Windows.Forms.FormWindowState.Minimized;
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.Form1_FormClosing);
            this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.Form1_FormClosed);
            this.Load += new System.EventHandler(this.Form1_Load);
            this.contextMenuStrip1.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.NotifyIcon notifyIcon1;
        private System.Windows.Forms.ContextMenuStrip contextMenuStrip1;
        private ToolStripMenuItem toolStripMenuItemBS;
        private ToolStripMenuItem ToolStripMenuItemDisco;
        private ToolStripMenuItem AutoControlToolStripMenuItem;
        private ToolStripMenuItem WakeUpNowToolStripMenuItem;
        private ToolStripMenuItem StandbyNowToolStripMenuItem;
        private ToolStripMenuItem RetryFailedToolStripMenuItem;
        private ToolStripSeparator toolStripSeparatorBS;
        private ToolStripMenuItem hMDToolStripMenuItem;
        private ToolStripMenuItem ToolStripMenuItemHmd;
        private ToolStripMenuItem toolStripRunAtStartup;
        private ToolStripMenuItem toolStripMenuItem4;
        private ToolStripMenuItem bSManagerVersionToolStripMenuItem;
        private ToolStripMenuItem Pimax_LH_ToolStripMenuItem;
        private ToolStripMenuItem Pimax_DB_ToolStripMenuItem;
        private ToolStripMenuItem documentationToolStripMenuItem;
        private ToolStripMenuItem licenseToolStripMenuItem;
        private ToolStripMenuItem createDesktopShortcutToolStripMenuItem;
        private ToolStripMenuItem toolStripDebugLog;
        private ToolStripMenuItem OpenLogFolderToolStripMenuItem;
        private ToolStripMenuItem quitToolStripMenuItem;
        private ToolStripMenuItem RuntimeToolStripMenuItem;
        private ToolStripMenuItem OpenXRToolStripMenuItem;
        private ToolStripMenuItem SteamVR_LH_ToolStripMenuItem;
        private ToolStripMenuItem SteamVR_DB_ToolStripMenuItem;
        private ToolStripMenuItem disableProgressToastToolStripMenuItem;
    }
}

