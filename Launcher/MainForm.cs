using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using CCWin;
using System.IO;
using System.Diagnostics;
using System.Configuration;
using System.Threading;

namespace Launcher
{
    ///窗体还可以继承以下等多种主题：
    //Skin_Color，Skin_DevExpress，Skin_Mac，Skin_Metro，Skin_VS
    public partial class MainForm : CCSkinMain
    {
        string callBackPath, callBackExeName;
        bool loadTimeUP = false;
        public MainForm()
        {
            InitializeComponent();
            DirectoryInfo dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            callBackExeName = ConfigurationManager.AppSettings["CallbackExeName"];
            callBackPath = dir + this.callBackExeName;

        }

        private void MainForm_Load(object sender, EventArgs e)
        {

            new Task(() =>
            {

                string processName = this.callBackExeName.Substring(0, this.callBackExeName.Length - 4);
                KillProcess(processName);
                if (File.Exists(this.callBackPath))
                {
                    System.Diagnostics.Process myProcess = System.Diagnostics.Process.Start(this.callBackPath);
                }
                for (int i = 0; i < 1; i++)
                {
                    this.Invoke(new Action(() =>
                    {
                        Random r = new Random();
                        int RandKey = r.Next(10, 15);
                        skinProgressBar1.Maximum = RandKey;
                        while (skinProgressBar1.Value != RandKey)
                        {
                            skinProgressBar1.Value += 1;
                            if (skinProgressBar1.Value < RandKey - 1)
                            {
                                Thread.Sleep(100);
                            }

                        }
                        skinProgressBar1.Value = (int)(skinProgressBar1.Value * (new Random().Next(1, 10) / 10));
                    }));
                }
                this.DialogResult = DialogResult.OK;
                loadTimeUP = true;
            }).Start();
            timer1.Start();
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (this.DialogResult != DialogResult.OK)
            {
                string processName = this.callBackExeName.Substring(0, this.callBackExeName.Length - 4);
                KillProcess(processName);
            }
            timer1.Stop();
        }

        private void timer1_Tick(object sender, EventArgs e)
        {

            if (loadTimeUP)
            {
                this.Close();
            }

        }

        /// <summary>
        /// 关闭进程
        /// </summary>
        /// <param name="processName">进程名</param>
        private void KillProcess(string processName)
        {
            Process[] myproc = Process.GetProcesses();
            foreach (Process item in myproc)
            {
                if (item.ProcessName == processName)
                {
                    item.Kill();
                }
            }

        }
    }
}
