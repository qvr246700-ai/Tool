using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
//using System.Threading.Tasks;
using System.Windows.Forms;
using ABB.Robotics.Controllers;
using ABB.Robotics.Controllers.Discovery;
using ABB.Robotics.Controllers.RapidDomain;
using ABB.Robotics.Controllers.IOSystemDomain;
using ABB.Robotics.Controllers.MotionDomain;
using ABB.Robotics.Controllers.Messaging;
using System.Net;
using System.Net.Sockets;
using System.Collections;
using System.Windows.Forms.DataVisualization.Charting;
using ABB.Robotics.Controllers.EventLogDomain;
using System.Data.SQLite;
using PCSDK.Entity;
using System.Diagnostics;
using PCSDK.Tools;
using System.Runtime.Remoting.Metadata.W3cXsd2001;
using System.Security.Policy;
using static System.Windows.Forms.AxHost;
using System.IO;
using System.Text.RegularExpressions;
using System.Reflection.Emit;

namespace PCSDK
{
    public partial class Form1 : Form
    {
        private NetworkScanner scanner = null;
        private Controller controller = null;
        private Task[] tasks = null;
        private Task taskload = null;
        private Module moduleload = null;
        private Routine routineload = null;
        private NetworkWatcher networkwatcher = null;
        private MotionSystem aMotionSystem;
        static WorkObj workObj;
        bool runningFlag = true;
        bool updateForceZFinish = true;
        string fileName = "";
        Queue q = new Queue();//曲线
        double ForceRef = 0;
        double ForceBase = 0;
        Color out0 = Color.LightGreen;
        Color out1 = Color.Red;
        Color in0 = Color.DarkGray;
        Color in1 = Color.LightGreen;
        Socket listener;
        public Form1()
        {
            InitializeComponent();
            tabPage5.Parent = null;
            tabPage6.Parent = null;
            config.DatabaseFile = @"MySqlite.db";
            //创建一个控制器扫描器的实例
            this.scanner = new NetworkScanner();

            ////创建终结点EndPoint
            //IPAddress ip = System.Net.IPAddress.Parse(this.textBox1.Text);
            //NetworkScanner.AddRemoteController(ip);

            //开始扫描网络中存在的控制器
            this.scanner.Scan();
            //获取扫描到的控制器集合
            ControllerInfoCollection controllers = scanner.Controllers;

            ListViewItem item = null;
            //将获取的控制器集合，逐一添加到列表中
            foreach (ControllerInfo controllerInfo in controllers)
            {
                //创建列表的项目（同时添加控制器系统名称）
                item = new ListViewItem(controllerInfo.SystemName);
                //添加控制器系统的ID
                item.SubItems.Add(controllerInfo.Id);
                //获取控制器的可用性
                item.SubItems.Add(controllerInfo.Availability.ToString());
                //添加控制器类型标志（是否为虚拟控制器或者实际的控制器）
                item.SubItems.Add(controllerInfo.IsVirtual.ToString());
                //添加IP地址
                item.SubItems.Add(controllerInfo.IPAddress.ToString());
                //添加控制器版本信息
                item.SubItems.Add(controllerInfo.Version.ToString());
                //添加控制器名称
                item.SubItems.Add(controllerInfo.ControllerName);
                //存储控制器对象
                item.Tag = controllerInfo;
                //指定图标序号
                item.ImageIndex = 0;
                //添加控制器到列表
                this.listView1.Items.Add(item);
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {

            if (!System.IO.File.Exists(config.DatabaseFile))
            {
                SQLiteConnection.CreateFile(config.DatabaseFile);
                createTable();
            }
            new Thread(new ThreadStart(forceServer)).Start();

            for (int i = 0; i < 1000; i++)
            {
                q.Enqueue(0.0);
            }
            InitChart();
            cbxSymbolType.SelectedIndex = 0;
            //创建控制器监视对象
            this.networkwatcher = new NetworkWatcher(scanner.Controllers);
            //注册控制器发现事件处理函数
            this.networkwatcher.Found += new EventHandler<NetworkWatcherEventArgs>(HandleFoundEvent);
            //注册控制器丢失事件处理函数
            //this.networkwatcher.Lost += new EventHandler<NetworkWatcherEventArgs>(HandleLostEvent);
            //开启控制器的监视事件处理
            this.networkwatcher.EnableRaisingEvents = true;
            //MessageBox.Show("请先连接一个控制器再进行操作");
        }
        void createTable()
        {
            #region WorkObj
            SQLiteTable tb = new SQLiteTable("WorkObj");//工件
            tb.Columns.Add(new SQLiteColumn("Id", ColType.Integer, true, true, true, ""));
            tb.Columns.Add(new SQLiteColumn("Name", ColType.Text, false, false, true, ""));
            tb.Columns.Add(new SQLiteColumn("PathName", ColType.Text, false, false, true, ""));
            tb.Columns.Add(new SQLiteColumn("Mesh", ColType.Text, false, false, true, ""));
            tb.Columns.Add(new SQLiteColumn("Avatar", ColType.Text, false, false, true, ""));
            tb.Columns.Add(new SQLiteColumn("Angle", ColType.Text, false, false, true, ""));
            tb.Columns.Add(new SQLiteColumn("ForcePolish", ColType.Text, false, false, true, ""));
            tb.Columns.Add(new SQLiteColumn("IsDeleted", ColType.Integer, false, false, true, ""));
            // Execute Table Creation

            #endregion
            #region  WorkRecord
            SQLiteTable tb1 = new SQLiteTable("WorkRecord");//工件打磨记录
            tb1.Columns.Add(new SQLiteColumn("Id", ColType.Integer, true, true, true, ""));
            tb1.Columns.Add(new SQLiteColumn("Name", ColType.Text, false, false, true, ""));
            tb1.Columns.Add(new SQLiteColumn("StartDate", ColType.DateTime, false, false, true, ""));
            tb1.Columns.Add(new SQLiteColumn("EndDate", ColType.DateTime, false, false, true, ""));
            tb1.Columns.Add(new SQLiteColumn("ForcePolish", ColType.Text, false, false, true, ""));
            tb1.Columns.Add(new SQLiteColumn("Angle", ColType.Text, false, false, true, ""));

            #endregion
            #region  Sandpaper


            #endregion
            #region  Sandpaper


            #endregion
            using (SQLiteConnection conn = new SQLiteConnection(config.DataSource))
            {
                using (SQLiteCommand cmd = new SQLiteCommand())
                {
                    conn.Open();
                    cmd.Connection = conn;

                    SQLiteHelper sh = new SQLiteHelper(cmd);

                    sh.DropTable("WorkObj");
                    sh.CreateTable(tb);
                    sh.DropTable("WorkRecord");
                    sh.CreateTable(tb1);
                    conn.Close();
                }
            }
        }
        /// <summary>
        /// 初始化图表
        /// </summary>
        private void InitChart()
        {
            //定义图表区域
            this.chart1.ChartAreas.Clear();
            ChartArea chartArea1 = new ChartArea("C1");
            this.chart1.ChartAreas.Add(chartArea1);
            //定义存储和显示点的容器
            this.chart1.Series.Clear();
            Series series1 = new Series("当前值");
            series1.Font = new System.Drawing.Font("微软雅黑", 18F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            Series series2 = new Series("设定值");
            series2.Font = new System.Drawing.Font("微软雅黑", 18F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            //series1.IsVisibleInLegend = false;
            //series1.ChartArea = "C1";
            this.chart1.Series.Add(series1);
            this.chart1.Series.Add(series2);
            //设置图表显示样式
            this.chart1.ChartAreas[0].AxisX.LabelStyle.Enabled = false;
            //this.chart1.ChartAreas[0].AxisY.LabelStyle.Enabled = false;
            this.chart1.ChartAreas[0].AxisY.Minimum = -50;
            this.chart1.ChartAreas[0].AxisY.Maximum = 150;
            //this.chart1.ChartAreas[0].AxisY.Interval = 20;
            this.chart1.ChartAreas[0].AxisX.Interval = 100;
            this.chart1.ChartAreas[0].AxisY.IsStartedFromZero = false;
            this.chart1.ChartAreas[0].AxisX.MajorGrid.LineColor = System.Drawing.Color.Silver;
            this.chart1.ChartAreas[0].AxisX.MajorGrid.LineDashStyle = ChartDashStyle.Dot;
            this.chart1.ChartAreas[0].AxisY.MajorGrid.LineColor = System.Drawing.Color.Silver;
            this.chart1.ChartAreas[0].AxisY.MajorGrid.LineDashStyle = ChartDashStyle.Dot;
            //设置标题
            this.chart1.Titles.Clear();
            this.chart1.Titles.Add("S01");
            this.chart1.Titles[0].Text = "打磨力监控曲线";
            this.chart1.Titles[0].ForeColor = Color.RoyalBlue;
            this.chart1.Titles[0].Font = new System.Drawing.Font("微软雅黑", 14F);
            //设置图表显示样式
            this.chart1.Series[0].Color = Color.Green;
            this.chart1.Series[0].ChartType = SeriesChartType.Line;
            this.chart1.Series[0].Points.Clear();
            this.chart1.Series[1].Color = Color.Brown;
            this.chart1.Series[1].ChartType = SeriesChartType.Line;
            this.chart1.Series[1].Points.Clear();
        }

        /// <summary>
        /// 网络设备监听
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        void HandleFoundEvent(object sender, NetworkWatcherEventArgs e)
        {
            try
            {
                this.Invoke(new EventHandler<NetworkWatcherEventArgs>(AddControllerToListView), new Object[] { this, e });

            }
            catch (Exception ex)
            {

                MessageBox.Show(ex.ToString());
            }
        }
        /// <summary>
        /// 刷新设备列表
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void AddControllerToListView(object sender, NetworkWatcherEventArgs e)
        {
            ControllerInfo controllerInfo = e.Controller;
            ListViewItem item = new ListViewItem(controllerInfo.SystemName);
            item.SubItems.Add(controllerInfo.Id);
            item.SubItems.Add(controllerInfo.Availability.ToString());
            item.SubItems.Add(controllerInfo.IsVirtual.ToString());
            item.SubItems.Add(controllerInfo.IPAddress.ToString());
            item.SubItems.Add(controllerInfo.Version.ToString());
            item.SubItems.Add(controllerInfo.ControllerName);
            this.listView1.Items.Add(item);
            item.Tag = controllerInfo;
            item.ImageIndex = 0;
        }


        private void listView1_DoubleClick(object sender, EventArgs e)
        {
            timer_signalRefresh.Enabled = false;
            if (listView1.SelectedItems.Count > 0)
            {
                //选择控制器进行处理
                ListViewItem item = this.listView1.SelectedItems[0];
                //首先判断控制器对象的有效性（之前已经将控制器信息的对象储存到Tag中）
                if (item.Tag != null)
                {
                    //从控制器信息创建一个控制器对象
                    ControllerInfo controllerInfo = (ControllerInfo)item.Tag;
                    if (controllerInfo.Availability == Availability.Available)
                    {
                        if (this.controller != null)
                        {
                            //注销登录
                            this.controller.Logoff();
                            //清理并回收控制器对象
                            this.controller.Dispose();
                            this.controller = null;
                        }
                        //获取选择的控制器对象，使之成为后续操作的全局对象
                        this.controller = ControllerFactory.CreateFrom(controllerInfo);
                        //登录控制器
                        this.controller.Logon(UserInfo.DefaultUser);
                        this.subscribe();
                        timer_signalRefresh.Enabled = true;
                    }
                    else
                    {
                        MessageBox.Show("Selected controller not available.");
                    }
                }
            }
        }
        #region 订阅
        void subscribe()
        {
            try
            {
                RapidData rd = controller.Rapid.GetRapidData("force", "MainModule", "forceZ");
                //if (rd != null)
                //{
                //    //添加对forceZ值的订阅
                //    rd.ValueChanged += new EventHandler<DataValueChangedEventArgs>(forceZ_ValueChanged);
                //}
                rd = controller.Rapid.GetRapidData("pcsocket", "MainModule", "forceBase");
                if (rd != null)
                {
                    //添加对forceRef值的订阅
                    rd.ValueChanged += new EventHandler<DataValueChangedEventArgs>(forceBase_ValueChanged);
                }
                ABB.Robotics.Controllers.EventLogDomain.EventLog log = controller.EventLog;
                //添加对事件日志的订阅
                log.MessageWritten += new EventHandler<MessageWrittenEventArgs>(msg_WrittenChanged);
                //添加对stateChanged事件的订阅
                controller.StateChanged += new EventHandler<StateChangedEventArgs>(controller_StateChanged);
                //添加对运行模式的订阅
                controller.Rapid.ExecutionStatusChanged += new EventHandler<ExecutionStatusChangedEventArgs>(exe_StateChanged);
                //添加对操作模式的订阅
                controller.OperatingModeChanged += new EventHandler<OperatingModeChangeEventArgs>(op_StateChanged);
                //添加对I/O板卡信号的订阅
                SignalCollection signals = controller.IOSystem.GetSignals(IOFilterTypes.Unit, "Local_IO");
                foreach (Signal signal in signals)
                {
                    signal.Changed += new EventHandler<SignalChangedEventArgs>(sig_Changed);
                }
                //添加对UImessage类型信息的订阅
                controller.Rapid.UIInstruction.UIInstructionEvent += new UIInstructionEventHandler(OnUIInstructionEvent);

            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }

        }
        #region UImessage类型信息
        void OnUIInstructionEvent(object sender, UIInstructionEventArgs e)
        {
            try
            {
                this.Invoke(new EventHandler(UpdateGUIUimessage), sender, e);
            }
            catch (Exception ex)
            {

                MessageBox.Show(ex.ToString());
            }

        }
        void UpdateGUIUimessage(object sender, System.EventArgs e)
        {
            UIInstructionEventArgs ex = (UIInstructionEventArgs)e;
            txt_ui.Text = txt_ui + ex.EventMessage.ToString() + "\r\n";
        }
        #endregion
        #region I/O状态
        void sig_Changed(object sender, SignalChangedEventArgs e)
        {
            try
            {
                this.Invoke(new EventHandler(updateSignal), sender, e);

            }
            catch (Exception ex)
            {

                MessageBox.Show(ex.ToString());
            }
        }
        /// <summary>
        /// 更新信号控件显示状态
        /// </summary>
        /// <param name="sig"></param>
        void updateSignal(object sender, System.EventArgs e)
        {
            Signal sig = (Signal)sender;
            string name = sig.Name;
            switch (sig.Type)
            {
                case SignalType.AnalogInput:
                    break;
                case SignalType.AnalogOutput:
                    break;
                case SignalType.DigitalInput:
                    System.Windows.Forms.Label lb = FindControl(groupBox2, name) as System.Windows.Forms.Label;
                    if (lb == null)
                    {
                        break;
                    }
                    if (sig.Value == 0)
                    {
                        if (lb.Name == "Local_IO_0_DI7")
                        {
                            lb_dev_meshhave.Text = "缺纸";
                            lb_dev_meshhave.BackColor = Color.Red;
                            lb_dev_meshhave.ForeColor = Color.White;
                        }
                        lb.BackColor = in0;
                    }
                    else
                    {
                        if (lb.Name == "Local_IO_0_DI7")
                        {
                            lb_dev_meshhave.Text = "有";
                            lb_dev_meshhave.BackColor = in1;
                            lb_dev_meshhave.ForeColor = Color.Black;
                        }
                        else if (lb.Name == "Local_IO_0_DI14")
                        {
                            ucSwitchSafedoor.Checked = false;
                        }
                        else if (lb.Name == "Local_IO_0_DI15")
                        {
                            ucSwitchSafedoor.Checked = true;
                        }

                        lb.BackColor = in1;
                    }
                    break;
                case SignalType.DigitalOutput:
                    Button btn = FindControl(groupBox2, name) as Button;
                    if (btn == null)
                    {
                        break;
                    }

                    if (sig.Value == 0)
                    {
                        btn.BackColor = out0;
                        if (btn.Name == "Local_IO_0_DO12")
                        {
                            ucSwitchTool.Checked = true;
                        }
                        else if (btn.Name == "Local_IO_0_DO11")
                        {
                            ucSwitchSucker.Checked = true;
                        }
                        else if (btn.Name == "Local_IO_0_DO7")
                        {
                            ucSwitchMeshPush.Checked = false;
                        }

                    }
                    else
                    {
                        btn.BackColor = out1;
                        if (btn.Name == "Local_IO_0_DO12")
                        {
                            ucSwitchTool.Checked = false;
                        }
                        else if (btn.Name == "Local_IO_0_DO11")
                        {
                            ucSwitchSucker.Checked = false;
                        }
                        else if (btn.Name == "Local_IO_0_DO7")
                        {
                            ucSwitchMeshPush.Checked = true;
                        }
                    }
                    break;
                case SignalType.GroupInput:
                    break;
                case SignalType.GroupOutput:
                    break;
                case SignalType.Unknown:
                    break;
                default:
                    break;
            }
        }
        #endregion
        #region 控制器状态
        void controller_StateChanged(object sender, StateChangedEventArgs e)
        {
            try
            {
                this.Invoke(new EventHandler(UpdateGUIstate), sender, e);
            }
            catch (Exception ex)
            {

                MessageBox.Show(ex.ToString());
            }
        }

        //EmergencyStop ：Emergency stop state.

        //EmergencyStopReset ：Emergency stop reset state.

        //GuardStop ：Guard stop state.

        //Init ：Initialize state.

        //MotorsOff ：Motors off state.

        //MotorsOn ：Motors on state.

        //SystemFailure ：System failure state.

        //Unknown ：Unknown state.
        void UpdateGUIstate(object sender, System.EventArgs e)
        {
            lbState.Text = controller.State.ToString();
        }
        #endregion
        #region 运行模式
        void exe_StateChanged(object sender, ExecutionStatusChangedEventArgs e)
        {
            try
            {
                this.Invoke(new EventHandler(UpdateGUIexe_state), sender, e);
            }
            catch (Exception ex)
            {

                MessageBox.Show(ex.ToString());
            }

        }


        //Unknown:Status is unknown.

        //Running:At least one normal RAPID task is executing or performing regain.

        //Stopped:No normal RAPID task is executing or performing regain.
        void UpdateGUIexe_state(object sender, System.EventArgs e)
        {
            lbExeState.Text = controller.Rapid.ExecutionStatus.ToString();
        }

        #endregion
        #region 操作模式




        void op_StateChanged(object sender, OperatingModeChangeEventArgs e)
        {
            try
            {
                this.Invoke(new EventHandler(UpdateGUIOp_state), sender, e);
            }
            catch (Exception ex)
            {

                MessageBox.Show(ex.ToString());
            }

        }
        //Auto ：Automatic mode(production)

        //AutoChange ：A change to automatic mode has been requested.

        //Init ：Initialize mode.

        //ManualFullSpeed ：Manual full speed mode.

        //ManualFullSpeedChange ：A change to manual full speed has been requested.

        //ManualReducedSpeed ：Manual reduced speed mode

        //NotApplicable ：Controller operating mode is not applicable in current controller state.
        void UpdateGUIOp_state(object sender, System.EventArgs e)
        {
            lbOpState.Text = controller.OperatingMode.ToString();
        }
        #endregion
        #region forceZ



        void updateForceZ(string str)
        {
            updateForceZFinish = false;
            int i = 0;
            double d = Convert.ToDouble(str);

            double forceZ = 0;
            if (workObj == null)
            {
                forceZ = d;
            }
            else
            {
                if (ForceBase - d > 20)
                {
                    forceZ = ForceRef - (ForceRef - ForceBase + d) * 0.1;
                }
                else
                {
                    forceZ = (ForceBase - d) * 0.1;
                }

                //forceZ = ForceBase - d;

            }

            lb_dev_force.Text = forceZ.ToString("N");
            //Console.WriteLine(forceZ + "   " + DateTime.Now.ToString("mm.ss.fff"));
            q.Enqueue(forceZ);
            q.Dequeue();

            this.chart1.Series[1].Points.Clear();
            for (i = 0; i < 1000; i++)
            {
                this.chart1.Series[1].Points.AddXY(i, ForceRef);
            }

            this.chart1.Series[0].Points.Clear();
            i = 0;
            foreach (double c in q)
            {
                this.chart1.Series[0].Points.AddXY(i, c);
                i++;
            }
            //autoUpdateAxsisY(this.chart1, Convert.ToDouble(forceZ));
            updateForceZFinish = true;
        }
        #endregion
        #region ForceBase

        void forceBase_ValueChanged(object sender, DataValueChangedEventArgs e)
        {
            try
            {
                this.Invoke(new EventHandler(updateForceBase), sender, e);
            }
            catch (Exception ex)
            {

                MessageBox.Show(ex.ToString());
            }
        }

        void updateForceBase(object sender, System.EventArgs e)
        {
            RapidData forceZ = (RapidData)sender;
            ForceBase = Convert.ToDouble(forceZ.Value);
            lb_dev_forcebase.Text = ForceBase.ToString();
        }
        #endregion
        #region 示例
        private void button2_Click(object sender, EventArgs e)
        {
            try
            {
                RapidData rd = controller.Rapid.GetRapidData("T_ROB1", "TestModule", "Angle");
                rd.ValueChanged += Rd_ValueChanged;
                //创建新的RAPID数据对象
                //ABB.Robotics.Controllers.RapidDomain.Num rdAngle = (ABB.Robotics.Controllers.RapidDomain.Num)rd.Value;
                //this.textPosition.Text = "FlgFinish is " + rdAngle.ToString();
            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("Mastership is held by another client." + ex.Message);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Unexpected error occurred: " + ex.Message);
            }
        }

        private void Rd_ValueChanged(object sender, DataValueChangedEventArgs e)
        {
            RapidData rd = controller.Rapid.GetRapidData("T_ROB1", "TestModule", "Angle");
            ABB.Robotics.Controllers.RapidDomain.String rdAngle = (ABB.Robotics.Controllers.RapidDomain.String)rd.Value;

            //ABB.Robotics.Controllers.RapidDomain.Num rdAngle = (ABB.Robotics.Controllers.RapidDomain.Num)rd.Value;
            this.textPosition.Text = "FlgFinish is " + rdAngle.ToString();
            //throw new NotImplementedException();
        }
        #endregion
        #region 日志

        void msg_WrittenChanged(object sender, MessageWrittenEventArgs e)
        {

            int AlarmNo;
            AlarmNo = e.Message.CategoryId * 10000 + e.Message.Number;
            this.Invoke(new Action(() => { this.textInfo.Text = e.Message.Timestamp + "  " + AlarmNo.ToString() + "  " + e.Message.Title + "  " + "\r\n" + this.textInfo.Text; }));

        }
        #endregion
        #endregion


        /// <summary>
        /// 刷新所有信号
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void button8_Click(object sender, EventArgs e)
        {
            if (controller == null)
            {
                MessageBox.Show("控制器未连接！");
                return;
            }
            SignalCollection signals = controller.IOSystem.GetSignals(IOFilterTypes.Unit, "Local_IO");
            foreach (Signal item in signals)
            {
                updateSignal(item, e);
            }

        }

        /// <summary>
        /// 按名称查找控件
        /// </summary>
        /// <param name="parentControl">查找控件的父容器控件</param>
        /// <param name="findCtrlName">查找控件名称</param>
        /// <returns>若没有查找到返回NULL</returns>
        public static Control FindControl(Control parentControl, string findCtrlName)
        {
            if (!string.IsNullOrEmpty(findCtrlName) && parentControl != null)
            {
                foreach (Control ctrl in parentControl.Controls)
                {
                    Control _findedControl;
                    if (ctrl.Name.Equals(findCtrlName))
                    {
                        _findedControl = ctrl;
                        return _findedControl;
                    }
                    else if (ctrl.Controls.Count > 0)
                    {
                        _findedControl = FindControl(ctrl, findCtrlName);
                        if (_findedControl != null)
                        {
                            return _findedControl;
                        }
                    }
                }
            }
            return null;
        }

        private void DO0_Click(object sender, EventArgs e)
        {
            if (controller == null || !controller.Connected || !timer_signalRefresh.Enabled)
            {
                MessageBox.Show("请先连接机器人控制器");
                return;
            }
            try
            {
                Button button = (Button)sender;
                Signal signal1 = controller.IOSystem.GetSignal(button.Name);
                DigitalSignal sig = (DigitalSignal)signal1;

                if (sig.Value == 1)
                {

                    sig.Reset();
                }
                else
                {

                    sig.Set();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }

        }

        private void button9_Click(object sender, EventArgs e)
        {
            GetTask();
            //if (cbxTask.Text != "")
            //{
            //    GetModule();
            //    if (cbxModule.Text != null)
            //    {
            //        GetRoutine();
            //    }
            //}
        }
        void GetTask()
        {
            try
            {
                if (controller == null)
                {
                    MessageBox.Show("控制器未连接");
                    return;
                }
                tasks = controller.Rapid.GetTasks();
                cbxTask.Items.Clear();
                for (int i = 0; i < tasks.Length; i++)
                {
                    cbxTask.Items.Add(tasks[i].Name.ToString());
                }
                if (tasks.Length > 0)
                {
                    cbxTask.Text = tasks[0].Name.ToString();

                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }


        }
        void GetModule()
        {
            if (controller == null)
            {
                MessageBox.Show("控制器未连接");
                return;
            }
            Task task = controller.Rapid.GetTask(cbxTask.Text);
            Module[] modules = task.GetModules();
            cbxModule.Items.Clear();
            for (int i = 0; i < modules.Length; i++)
            {
                cbxModule.Items.Add(modules[i].Name.ToString());
            }
            if (modules.Length > 0)
            {
                cbxModule.Text = modules[0].Name.ToString();
            }

        }
        void GetRoutine()
        {
            if (controller == null)
            {
                MessageBox.Show("控制器未连接");
                return;
            }
            Task task = controller.Rapid.GetTask(cbxTask.Text);
            Module module = task.GetModule(cbxModule.Text);
            Routine[] routines = module.GetRoutines();
            cbxRoutine.Items.Clear();
            for (int i = 0; i < routines.Length; i++)
            {
                cbxRoutine.Items.Add(routines[i].Name.ToString());
            }
            if (routines.Length > 0)
            {
                cbxRoutine.Text = routines[0].Name.ToString();
                routineload = moduleload.GetRoutine(cbxRoutine.Text);
            }

        }

        private void cbxTask_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cbxTask.Text != "")
            {
                taskload = controller.Rapid.GetTask(cbxTask.Text);
                GetModule();
                if (cbxModule.Text != null)
                {
                    GetRoutine();
                }
            }
        }

        private void cbxModule_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cbxModule.Text != "")
            {
                moduleload = taskload.GetModule(cbxModule.Text);
                GetRoutine();
            }
        }

        private void btnSetPoint_Click(object sender, EventArgs e)
        {
            string s1 = "";
            s1 = cbxRoutine.SelectedItem.ToString();
            try
            {
                using (Mastership m = Mastership.Request(controller.Rapid))
                {
                    taskload.SetProgramPointer(moduleload.Name, s1);
                    MessageBox.Show("程序指针已被设置到 " + s1);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
                throw;
            }
        }

        private void pptomain_Click(object sender, EventArgs e)
        {
            try
            {
                if (controller.OperatingMode == ControllerOperatingMode.Auto)
                {
                    tasks = controller.Rapid.GetTasks();
                    using (Mastership m = Mastership.Request(controller.Rapid))
                    {
                        foreach (Task item in tasks)
                        {
                            item.ResetProgramPointer();
                        }
                        MessageBox.Show("程序指针已复位");
                    }
                }
                else
                {
                    MessageBox.Show("请切换到自动模式");
                }
            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("权限被其他客户断占有" + ex.Message);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }
        }

        private void btnGetAllData_Click(object sender, EventArgs e)
        {
            try
            {
                tasks = controller.Rapid.GetTasks();
                RapidSymbolSearchProperties prop = RapidSymbolSearchProperties.CreateDefault();
                prop.Types = SymbolTypes.Data;
                prop.InUse = false;
                prop.LocalSymbols = false;
                prop.Recursive = true;
                prop.SearchMethod = SymbolSearchMethod.Block;
                RapidSymbol[] symbols = null;
                if (CkbRoutine.Checked)
                {
                    symbols = routineload.SearchRapidSymbol(prop, cbxSymbolType.SelectedItem.ToString(), string.Empty);
                    lbDataSearchField.Text = taskload.Name + "→" + moduleload.Name + "→" + routineload.Name;
                }
                else
                {
                    if (ckbModule.Checked)
                    {
                        symbols = moduleload.SearchRapidSymbol(prop, cbxSymbolType.SelectedItem.ToString(), string.Empty);
                        lbDataSearchField.Text = taskload.Name + "→" + moduleload.Name;
                    }
                    else
                    {
                        if (taskload == null)
                        {
                            lbDataSearchField.Text = "未选择任务";
                            MessageBox.Show("读取范围不明确，至少选择一个任务再试");
                        }
                        else
                        {
                            symbols = taskload.SearchRapidSymbol(prop, cbxSymbolType.SelectedItem.ToString(), string.Empty);
                            lbDataSearchField.Text = taskload.Name;
                        }
                    }
                }
                this.lsvData.Items.Clear();
                foreach (RapidSymbol symbol in symbols)
                {
                    RapidData rd = tasks[0].GetRapidData(symbol);
                    ListViewItem item = new ListViewItem(symbol.Name);
                    item.SubItems.Add(symbol.Type.ToString());
                    item.SubItems.Add(rd.RapidType.ToString());
                    item.SubItems.Add(rd.Value != null ? rd.Value.ToString() : "");
                    item.Tag = symbol;
                    this.lsvData.Items.Add(item);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }

        }

        private void btnAlarm_Click(object sender, EventArgs e)
        {

            ABB.Robotics.Controllers.EventLogDomain.EventLog log = controller.EventLog;
            ABB.Robotics.Controllers.EventLogDomain.EventLogCategory cat;
            //cat = log.GetCategory(ABB.Robotics.Controllers.EventLogDomain.CategoryType.Common);
            cat = log.GetCategory(0);
            this.textInfo.Text = cat.Name + ":";
            foreach (ABB.Robotics.Controllers.EventLogDomain.EventLogMessage msg in cat.Messages)
            {

                //if (msg.Type == ABB.Robotics.Controllers.EventLogDomain.EventLogEntryType.Error)
                //{
                //    this.textInfo.Text += "\r\n";
                //    this.textInfo.Text += msg.Title;
                //}
                int AlarmNo;
                AlarmNo = msg.CategoryId * 10000 + msg.Number;
                this.textInfo.Text = this.textInfo.Text + msg.Timestamp + "  " + AlarmNo.ToString() + "  " + msg.Title + "  " + "\r\n";
            }

            //this.textInfo.Text += "\r\n";
            //this.textInfo.Text += info[1].FullName;
            //controller.FileSystem.GetFile("HOME://TestModule.mod");


        }

        private void button12_Click(object sender, EventArgs e)
        {
            Frm_ChooseWorkobj frm = new Frm_ChooseWorkobj();
            frm.ShowDialog();
            if (frm.workObj != null)
            {
                workObj = frm.workObj;
                lb_wobj_name.Text = workObj.Name;
                lb_wobj_angle.Text = workObj.Angle.ToString();
                lb_wobj_polish.Text = workObj.ForcePolish.ToString();
                lb_wobj_mesh.Text = workObj.Mesh.ToString();
                Image img = ConverterTool.Base64ToImage(workObj.Avatar.ToString());
                pictureBox1.Image = img;
                ForceRef = int.Parse(workObj.ForcePolish);

                try
                {
                    //if (controller.OperatingMode == ControllerOperatingMode.Auto)
                    //{
                    using (Mastership m = Mastership.Request(controller.Rapid))
                    {
                        RapidData rd = controller.Rapid.GetRapidData("T_ROB1", "Main_test", "SubFiles");
                        ABB.Robotics.Controllers.RapidDomain.String s = (ABB.Robotics.Controllers.RapidDomain.String)rd.ReadItem(0);
                        //s.Value = "_000_000_000";
                        s.Value = workObj.PathName;
                        rd.WriteItem(s, 0);
                        //创建新的RAPID数据对象
                        //ABB.Robotics.Controllers.RapidDomain.ArrayData file = (ABB.Robotics.Controllers.RapidDomain.ArrayData)rd.Value;
                        //通过FillFromString，填充RAPID数据，这里字符串为要改写的新值 
                        //file.FillFromString("_000_000_000");
                        //更改数据完成
                        //rd.Value = file;
                    }
                    //}
                    //else
                    //{
                    //    MessageBox.Show("Automatic mode is required to start execution from a remote client.");
                    //}
                }
                catch (System.InvalidOperationException ex)
                {
                    MessageBox.Show("Mastership is held by another client." + ex.Message);
                }
                catch (System.Exception ex)
                {
                    MessageBox.Show("Unexpected error occurred: " + ex.Message);
                }
            }
        }


        void setDigitalSignal(Button btn, bool o)
        {
            try
            {


                Signal signal1 = controller.IOSystem.GetSignal(btn.Name);
                DigitalSignal sig = (DigitalSignal)signal1;
                if (!o)
                {
                    sig.Reset();
                }
                else
                {
                    sig.Set();
                }

            }
            catch (Exception)
            {
                throw;
            }
        }
        void doRotate(int angle)
        {
            if (Local_IO_0_DI1.BackColor == in1 && Local_IO_0_DI2.BackColor == in0 && Local_IO_0_DI3.BackColor == in1 && Local_IO_0_DI4.BackColor == in0)//已处于上限位
            {
                if (angle != 30)
                {
                    MessageBox.Show("工装角度未调节！");
                    return;
                }
                //if (Local_IO_0_DO1.BackColor == out0)
                //{
                //    setDigitalSignal(Local_IO_0_DO2, false);
                //    setDigitalSignal(Local_IO_0_DO1, true);
                //}
                return;
            }
            else if (Local_IO_0_DI1.BackColor == in0 && Local_IO_0_DI2.BackColor == in1 && Local_IO_0_DI5.BackColor == in1 && Local_IO_0_DI6.BackColor == in0)//已处于上限位
            {
                if (angle != 45)
                {
                    MessageBox.Show("工装角度未调节！");
                    return;
                }
                //if (Local_IO_0_DO1.BackColor == out0)
                //{
                //    setDigitalSignal(Local_IO_0_DO2, false);
                //    setDigitalSignal(Local_IO_0_DO1, true);
                //}
                return;
            }
            //else if (Local_IO_0_DI2.BackColor == in0 && Local_IO_0_DI2.BackColor == in0)//当前在下限位
            else
            {
                //if (Local_IO_0_DO2.BackColor == out0)
                //{
                //    setDigitalSignal(Local_IO_0_DO1, false);
                //    setDigitalSignal(Local_IO_0_DO2, true);
                //}
                //关闭限位1和2
                setDigitalSignal(Local_IO_0_DO3, false);
                setDigitalSignal(Local_IO_0_DO4, true);
                setDigitalSignal(Local_IO_0_DO5, false);
                setDigitalSignal(Local_IO_0_DO6, true);
                int waitTime = 3000;
                while (true)
                {
                    if (Local_IO_0_DI3.BackColor == in0 &&
                       Local_IO_0_DI4.BackColor == in1 &&
                       Local_IO_0_DI5.BackColor == in0 &&
                       Local_IO_0_DI6.BackColor == in1)
                    {
                        break;
                    }
                    waitTime -= 200;
                    if (waitTime < 0)
                    {
                        break;
                    }
                    Application.DoEvents();
                    Thread.Sleep(200);
                }

                if (Local_IO_0_DI3.BackColor == in1 || Local_IO_0_DI4.BackColor == in0)
                {
                    MessageBox.Show("限位1关闭异常");
                    return;
                }
                if (Local_IO_0_DI5.BackColor == in1 || Local_IO_0_DI6.BackColor == in0)
                {
                    MessageBox.Show("限位2关闭异常");
                    return;
                }
                //打开翻转气缸
                setDigitalSignal(Local_IO_0_DO2, false);
                setDigitalSignal(Local_IO_0_DO1, true);
                Thread.Sleep(4000);
                waitTime = 10000;
                while (true)
                {
                    if (Local_IO_0_DI1.BackColor == in1 && Local_IO_0_DI2.BackColor == in0 && angle == 30 ||
                        Local_IO_0_DI1.BackColor == in0 && Local_IO_0_DI2.BackColor == in1 && angle == 45)
                    {
                        break;
                    }
                    waitTime -= 200;
                    if (waitTime < 0)
                    {
                        break;
                    }
                    Application.DoEvents();
                    Thread.Sleep(200);
                }
                if (Local_IO_0_DI1.BackColor == in0 || Local_IO_0_DI2.BackColor == in1)
                {
                    MessageBox.Show("翻转气缸打开异常");
                    return;
                }
                //打开限位1或2
                if (angle == 30)
                {
                    setDigitalSignal(Local_IO_0_DO4, false);
                    setDigitalSignal(Local_IO_0_DO3, true);
                }
                else if (angle == 45)
                {
                    setDigitalSignal(Local_IO_0_DO6, false);
                    setDigitalSignal(Local_IO_0_DO5, true);
                }
            }
            //else
            //{
            //    MessageBox.Show("doRotate特殊情况:" + angle);
            //}
        }
        /// <summary>
        ///       角度1     角度2
        /// 30度  true      false
        /// 45度  false     true
        /// 0 度  false     false
        /// 其他  true      true
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnA30_Click(object sender, EventArgs e)
        {
            if (controller == null || !controller.Connected || !timer_signalRefresh.Enabled)
            {
                MessageBox.Show("请先连接机器人控制器");
                return;
            }
            doRotate(30);
        }
        private void btnA45_Click(object sender, EventArgs e)
        {
            if (controller == null || !controller.Connected || !timer_signalRefresh.Enabled)
            {
                MessageBox.Show("请先连接机器人控制器");
                return;
            }
            doRotate(45);
        }
        void doRotate0()
        {
            int waitTime = 3000;
            if (Local_IO_0_DI1.BackColor == in1 || Local_IO_0_DI2.BackColor == in1)//已处于非下限位
            {

                //关闭限位1或2

                setDigitalSignal(Local_IO_0_DO3, false);
                setDigitalSignal(Local_IO_0_DO4, true);

                setDigitalSignal(Local_IO_0_DO5, false);
                setDigitalSignal(Local_IO_0_DO6, true);

                while (true)
                {
                    if (Local_IO_0_DI3.BackColor == in0 &&
                       Local_IO_0_DI4.BackColor == in1 &&
                       Local_IO_0_DI5.BackColor == in0 &&
                       Local_IO_0_DI6.BackColor == in1)
                    {
                        break;
                    }
                    waitTime -= 200;
                    if (waitTime < 0)
                    {
                        break;
                    }
                    Application.DoEvents();
                    Thread.Sleep(200);
                }
                if (Local_IO_0_DI3.BackColor == in1 || Local_IO_0_DI4.BackColor == in0)
                {
                    MessageBox.Show("限位1关闭异常");
                    return;
                }
                if (Local_IO_0_DI5.BackColor == in1 || Local_IO_0_DI6.BackColor == in0)
                {
                    MessageBox.Show("限位2关闭异常");
                    return;
                }
                //关闭翻转气缸
                setDigitalSignal(Local_IO_0_DO1, false);
                setDigitalSignal(Local_IO_0_DO2, true);
                Thread.Sleep(4000);
                waitTime = 10000;
                while (true)
                {
                    if (Local_IO_0_DI2.BackColor == in0)
                    {
                        break;
                    }
                    waitTime -= 200;
                    if (waitTime < 0)
                    {
                        break;
                    }
                    Application.DoEvents();
                    Thread.Sleep(200);
                }
                if (Local_IO_0_DI2.BackColor == in1)
                {
                    MessageBox.Show("翻转气缸打开异常");
                    return;
                }
                //打开限位1和2

                setDigitalSignal(Local_IO_0_DO4, false);
                setDigitalSignal(Local_IO_0_DO3, true);
                setDigitalSignal(Local_IO_0_DO6, false);
                setDigitalSignal(Local_IO_0_DO5, true);
                waitTime = 3000;
                while (true)
                {
                    if (Local_IO_0_DI3.BackColor == in1 &&
                       Local_IO_0_DI4.BackColor == in0 &&
                       Local_IO_0_DI5.BackColor == in1 &&
                       Local_IO_0_DI6.BackColor == in0)
                    {
                        break;
                    }
                    waitTime -= 200;
                    if (waitTime < 0)
                    {
                        break;
                    }
                    Application.DoEvents();
                    Thread.Sleep(200);
                }
                if (Local_IO_0_DI3.BackColor == in0 || Local_IO_0_DI4.BackColor == in1)
                {
                    MessageBox.Show("限位1打开异常");
                    return;
                }
                if (Local_IO_0_DI5.BackColor == in0 || Local_IO_0_DI6.BackColor == in1)
                {
                    MessageBox.Show("限位2打开异常");
                    return;
                }
            }
            else if (Local_IO_0_DI1.BackColor == in0 &&
                       Local_IO_0_DI2.BackColor == in0)//当前在下限位
            {
                //if (Local_IO_0_DO2.BackColor == out0)
                //{
                //    setDigitalSignal(Local_IO_0_DO1, false);
                //    setDigitalSignal(Local_IO_0_DO2, true);
                //}
                return;

            }
            else
            {

            }
        }
        private void btnA0_Click(object sender, EventArgs e)
        {
            if (controller == null || !controller.Connected || !timer_signalRefresh.Enabled)
            {
                MessageBox.Show("请先连接机器人控制器");
                return;
            }
            doRotate0();
        }

        private void timer_signalRefresh_Tick(object sender, EventArgs e)
        {
            if (controller == null)
            {
                return;
            }
            try
            {
                SignalCollection signals = controller.IOSystem.GetSignals(IOFilterTypes.Unit, "Local_IO");
                foreach (Signal item in signals)
                {
                    updateSignal(item, e);
                }
            }
            catch (Exception)
            {


            }

            if (Local_IO_0_DO13.BackColor == out1)
            {
                lb_dev_vacuum.Text = "已打开";
                lb_dev_vacuum.BackColor = out1;
                lb_dev_vacuum.ForeColor = Color.White;
                ucSwitchVacuum.Checked = true;
            }
            if (Local_IO_0_DO16.BackColor == out1)
            {
                lb_dev_vacuum.Text = "已关闭";
                lb_dev_vacuum.BackColor = out0;
                lb_dev_vacuum.ForeColor = Color.Black;
                ucSwitchVacuum.Checked = false;
            }

            if (Local_IO_0_DI1.BackColor == in0 && Local_IO_0_DI2.BackColor == in0 && Local_IO_0_DI3.BackColor == in1 && Local_IO_0_DI4.BackColor == in0 && Local_IO_0_DI5.BackColor == in1 && Local_IO_0_DI6.BackColor == in0)
            {
                //0度 平
                lb_dev_angle.Text = "0";
                lb_dev_angle.BackColor = Color.Black;
                lb_dev_angle.ForeColor = Color.White;
            }
            else if (Local_IO_0_DI1.BackColor == in1 && Local_IO_0_DI2.BackColor == in0 && Local_IO_0_DI3.BackColor == in1 && Local_IO_0_DI4.BackColor == in0 && Local_IO_0_DI5.BackColor == in0 && Local_IO_0_DI6.BackColor == in1)
            {
                lb_dev_angle.Text = "30";
                lb_dev_angle.BackColor = in1;
                lb_dev_angle.ForeColor = Color.Black;
                //30度
            }
            else if (Local_IO_0_DI1.BackColor == in0 && Local_IO_0_DI2.BackColor == in1 && Local_IO_0_DI3.BackColor == in0 && Local_IO_0_DI4.BackColor == in1 && Local_IO_0_DI5.BackColor == in1 && Local_IO_0_DI6.BackColor == in0)
            {
                lb_dev_angle.Text = "45";
                lb_dev_angle.BackColor = in1;
                lb_dev_angle.ForeColor = Color.Black;
                //45度
            }
            else
            {
                lb_dev_angle.Text = "ERR";
                lb_dev_angle.BackColor = Color.Red;
                lb_dev_angle.ForeColor = Color.White;
            }
        }

        #region 纵坐标动态
        /// <summary>
        /// 缓冲池缓冲数据个数
        /// </summary>
        private int m_xBufferCount = 0;

        /// <summary>
        /// 缓冲池计数器
        /// </summary>
        private int m_xCnt = 0;

        /// <summary>
        /// 缓冲池类型声明
        /// </summary>
        private double[] m_dbBuffer;
        private int m_xScale = 300;
        /// <summary>
        /// 自动调账Y轴坐标范围，显示交流信号细节部分
        /// </summary>
        /// <param name="chart"></param>
        /// <param name="v"></param>
        public void autoUpdateAxsisY(System.Windows.Forms.DataVisualization.Charting.Chart chart, double v)
        {
            double max = 0;
            double min = 0;

            updateBuffer(v, ref max, ref min);

            if (++m_xCnt >= (int)m_xScale / 50)
            {
                m_xCnt = 0;

                double delta = max - min;

                if (delta < 100) return;

                chart.ChartAreas[0].AxisY.Minimum = (double)(int)(min - delta / 3);
                chart.ChartAreas[0].AxisY.Maximum = (double)(int)(max + delta / 3);
            }
        }


        /// <summary>
        /// 更新数据缓存，寻找最大最小值
        /// </summary>
        /// <param name="v"></param>
        /// <param name="max"></param>
        /// <param name="min"></param>
        public void updateBuffer(double v, ref double max, ref double min)
        {
            if ((int)m_xScale < 1) return;

            if (m_xBufferCount != m_xScale && (int)m_xScale >= 10)
            {
                m_xBufferCount = (int)m_xScale;
                m_dbBuffer = new double[m_xBufferCount];
            }

            m_dbBuffer[0] = v;

            max = v;
            min = v;

            for (int i = (int)m_xScale - 1; i > 0; i--)
            {
                m_dbBuffer[i] = m_dbBuffer[i - 1];

                if (m_dbBuffer[i] > max) max = m_dbBuffer[i];
                if (m_dbBuffer[i] < min) min = m_dbBuffer[i];
            }
        }
        #endregion

        #region 力控服务端
        Socket handler;//示教器力控数据
        object serverLock = new object();
        void forceServer()
        {

            // 创建一个用于监听的Socket
            listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

            // 绑定IP地址和端口号
            //IPAddress ipAddress = System.Net.IPAddress.Parse("192.168.125.206");
            IPAddress ipAddress = System.Net.IPAddress.Parse("127.0.0.1");
            IPEndPoint localEndPoint = new IPEndPoint(ipAddress, 5000);
            listener.Bind(localEndPoint);

            // 开始监听
            Console.WriteLine("Waiting for a connection...");
            listener.Listen(10);
            bool myConnected = false;
            void receive()
            {
                try
                {
                    while (true)
                    {
                        // 读取数据
                        byte[] buffer = new byte[2000];

                        int bytesRec = handler.Receive(buffer);
                        if (bytesRec > 0)
                        {
                            string data = Encoding.ASCII.GetString(buffer, 0, bytesRec);
                            //Console.WriteLine($"Received: {data}");
                            string[] s = data.Split(',');
                            foreach (var item in s)
                            {
                                string[] p = item.Split('=');
                                if (p.Length == 2 && p[0].Length > 0 && p[1].Length > 0)
                                {


                                    if (runningFlag)
                                    {
                                        try
                                        {
                                            this.Invoke(new Action(() => { updateForceZ(p[1]); }));
                                        }
                                        catch (Exception)
                                        {

                                        }
                                    }
                                }

                            }

                        }
                        else
                        {
                            myConnected = false;
                            handler.Shutdown(SocketShutdown.Both);
                            handler.Close();
                            break;
                        }
                    }
                }
                catch (Exception e)
                {

                    Console.WriteLine("**************receive**************：" + e.ToString());
                }


            }
            while (true)
            {
                if (!runningFlag)
                {
                    return;
                }
                if (handler != null && myConnected)
                {
                    Thread.Sleep(1000);
                    continue;
                }

                // 接受连接
                try
                {
                    handler = listener.Accept();
                }
                catch (Exception)
                {
                    return;
                }

                myConnected = true;
                Console.WriteLine($"Connected: {handler.RemoteEndPoint}");


                // 发送数据
                byte[] msg = Encoding.ASCII.GetBytes("Hello from server!");
                //handler.Send(msg);
                new Thread(new ThreadStart(receive)).Start();

                // 关闭连接
                //handler.Shutdown(SocketShutdown.Both);
                //handler.Close();
            }

        }
        #endregion
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {

            runningFlag = false;


            while (true)
            {
                if (!updateForceZFinish)
                {
                    Application.DoEvents();
                    Thread.Sleep(200);
                }
                else
                {
                    break;
                }
            }
            Dispose();
            if (handler != null)
            {
                try
                {
                    // 关闭连接
                    handler.Shutdown(SocketShutdown.Both);
                    handler.Close();
                }
                catch (Exception)
                {

                    throw;
                }

            }
            if (listener != null)
            {
                try
                {
                    listener.Close();
                }
                catch (Exception)
                {

                    throw;
                }
            }
        }



        private void button13_Click_1(object sender, EventArgs e)
        {
            try
            {
                //if (controller.OperatingMode == ControllerOperatingMode.Auto)
                //{
                using (Mastership m = Mastership.Request(controller.Rapid))
                {
                    RapidData rd = controller.Rapid.GetRapidData("T_ROB1", "Main_test", "SubFiles");
                    ABB.Robotics.Controllers.RapidDomain.String s = (ABB.Robotics.Controllers.RapidDomain.String)rd.ReadItem(0);
                    s.Value = "_000_000_000";
                    //s.Value = workObj.PathName;
                    rd.WriteItem(s, 0);
                    //创建新的RAPID数据对象
                    //ABB.Robotics.Controllers.RapidDomain.ArrayData file = (ABB.Robotics.Controllers.RapidDomain.ArrayData)rd.Value;
                    //通过FillFromString，填充RAPID数据，这里字符串为要改写的新值 
                    //file.FillFromString("_000_000_000");
                    //更改数据完成
                    //rd.Value = file;
                }
                //}
                //else
                //{
                //    MessageBox.Show("Automatic mode is required to start execution from a remote client.");
                //}
            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("Mastership is held by another client." + ex.Message);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Unexpected error occurred: " + ex.Message);
            }
        }

        #region demo
        /// <summary>
        /// 加载程序
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnLoad_Click(object sender, EventArgs e)
        {
            UserAuthorizationSystem uas = controller.AuthenticationSystem;
            try
            {
                if (uas.CheckDemandGrant(Grant.LoadRapidProgram))
                {
                    taskload = controller.Rapid.GetTask("T_ROB1");
                    using (Mastership m = Mastership.Request(controller.Rapid))
                    {
                        //Perform operation
                        string remoteDir = controller.FileSystem.RemoteDirectory;
                        //controller.FileSystem.PutFile("MyHandling//MyHandling.pgf");
                        controller.FileSystem.PutFile("MyHandling//TestModule.mod");
                        ABB.Robotics.Controllers.FileSystemDomain.ControllerFileSystemInfo[] info = controller.FileSystem.GetFilesAndDirectories("*");
                        this.textInfo.Text = "Modules number=" + info.Length.ToString();
                        foreach (ABB.Robotics.Controllers.FileSystemDomain.ControllerFileSystemInfo msg in info)
                        {

                        }
                        controller.FileSystem.GetFile("TestModule.mod");
                        //bool success = taskload.LoadProgramFromFile("HOME://MyHandling.pgf", RapidLoadMode.Replace);
                        bool success = taskload.LoadModuleFromFile("TestModule.mod", RapidLoadMode.Replace);
                        if (success) MessageBox.Show("load success");
                        else
                        {
                            MessageBox.Show("fail");
                            controller.Logoff();
                            controller.Dispose();
                        }
                    }
                }
                else MessageBox.Show("Authentic is wrong.");
            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("Mastership is held by another client." + ex.Message);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Unexpected error occurred: " + ex.Message);
            }
        }
        /// <summary>
        /// 启动程序
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void tnStart_Click(object sender, EventArgs e)
        {
            UserAuthorizationSystem uas = controller.AuthenticationSystem;
            try
            {
                if (uas.CheckDemandGrant(Grant.ExecuteRapid))
                {
                    if (controller.OperatingMode == ControllerOperatingMode.Auto)
                    {
                        //获取控制器的任务集合
                        tasks = controller.Rapid.GetTasks();
                        using (Mastership m = Mastership.Request(controller.Rapid))
                        {
                            //启动任务
                            //tasks[0].Start();
                            tasks[0].ResetProgramPointer();
                            controller.State = ControllerState.MotorsOn;
                            StartResult reslt = controller.Rapid.Start();
                            //显示启动结果，进行测试
                            MessageBox.Show(reslt.ToString());
                        }
                    }
                    else
                    {
                        MessageBox.Show("Automatic mode is required to start execution from a remote client.");
                    }
                }
                else MessageBox.Show("Authentic is wrong.");

            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("Mastership is held by another client." + ex.Message);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Unexpected error occurred: " + ex.Message);
            }
        }
        /// <summary>
        /// 停止程序
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnStop_Click(object sender, EventArgs e)
        {
            UserAuthorizationSystem uas = controller.AuthenticationSystem;
            try
            {
                if (uas.CheckDemandGrant(Grant.ExecuteRapid))
                {
                    if (controller.OperatingMode == ControllerOperatingMode.Auto)
                    {
                        tasks = controller.Rapid.GetTasks();
                        using (Mastership m = Mastership.Request(controller.Rapid))
                        {
                            //Perform operation
                            controller.Rapid.Stop();
                        }
                    }
                    else
                    {
                        MessageBox.Show("Automatic mode is required to start execution from a remote client.");
                    }
                }
                else MessageBox.Show("Authentic is wrong.");

            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("Mastership is held by another client." + ex.Message);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Unexpected error occurred: " + ex.Message);
            }
        }
        /// <summary>
        /// 注销
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnLogOff_Click(object sender, EventArgs e)
        {
            if (this.controller != null)
            {
                this.controller.Logoff();
                this.controller.Dispose();
                this.controller = null;
            }
        }

        private void btnGripper_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                //if (controller.OperatingMode == ControllerOperatingMode.Auto)
                //{
                //using (Mastership m = Mastership.Request(controller.Rapid))
                //{
                Signal sin = controller.IOSystem.GetSignal("doCloseClamp");
                //if (this.btnGripper.Checked)
                //    {
                //        //将数字信号置位
                //        ((DigitalSignal)controller.IOSystem.GetSignal("doCloseClamp")).Set();
                //    }
                //    else
                //    {
                //        //将数字信号复位
                //        ((DigitalSignal)controller.IOSystem.GetSignal("doCloseClamp")).Reset();
                //    }
                //}
                //}
                //else
                //{
                //    MessageBox.Show("Automatic mode is required to start execution from a remote client.");
                //}
            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("Mastership is held by another client." + ex.Message);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Unexpected error occurred: " + ex.Message);
            }
        }

        private void btnGetPosition_Click(object sender, EventArgs e)
        {
            //获取机械单元
            aMotionSystem = controller.MotionSystem;

            //获取当前激活的机械单元的位置
            RobTarget aRt = aMotionSystem.ActiveMechanicalUnit.GetPosition(CoordinateSystemType.WorkObject);
            //JointTarget aRt = aMotionSystem.ActiveMechanicalUnit.GetPosition();
            Tool tool = aMotionSystem.ActiveMechanicalUnit.Tool;
            WorkObject obj = aMotionSystem.ActiveMechanicalUnit.WorkObject;
            this.textPosition.Text = aRt.ToString();
            this.textPosition.Text += "\r\n";
            this.textPosition.Text += tool.Name + "=" + tool.Data.ToString();
            this.textPosition.Text += "\r\n";
            this.textPosition.Text += obj.Name + "=" + obj.Data.ToString();
        }

        private void btnModifyPickUp_Click(object sender, EventArgs e)
        {
            try
            {
                //if (controller.OperatingMode == ControllerOperatingMode.Auto)
                //{
                using (Mastership m = Mastership.Request(controller.Rapid))
                {
                    RapidData rd = controller.Rapid.GetRapidData("T_ROB1", "MainModule", "p10");
                    //创建新的RAPID数据对象
                    ABB.Robotics.Controllers.RapidDomain.RobTarget rdRobTarget = (ABB.Robotics.Controllers.RapidDomain.RobTarget)rd.Value;
                    rdRobTarget = controller.MotionSystem.ActiveMechanicalUnit.GetPosition(CoordinateSystemType.World);
                    this.textPosition.Text = rdRobTarget.ToString();
                    //通过FillFromString，填充RAPID数据，这里字符串为要改写的新值 
                    rdRobTarget.FillFromString2(textPosition.Text);
                    //更改数据完成
                    rd.Value = rdRobTarget;
                }
                //}
                //else
                //{
                //    MessageBox.Show("Automatic mode is required to start execution from a remote client.");
                //}
            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("Mastership is held by another client." + ex.Message);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Unexpected error occurred: " + ex.Message);
            }
        }

        private void btnModifyPutDown_Click(object sender, EventArgs e)
        {
            try
            {
                //if (controller.OperatingMode == ControllerOperatingMode.Auto)
                //{
                using (Mastership m = Mastership.Request(controller.Rapid))
                {
                    RapidData rd = controller.Rapid.GetRapidData("T_ROB1", "TestModule", "pPutDown");
                    //创建新的RAPID数据对象
                    ABB.Robotics.Controllers.RapidDomain.RobTarget rdRobTarget = (ABB.Robotics.Controllers.RapidDomain.RobTarget)rd.Value;
                    rdRobTarget = controller.MotionSystem.ActiveMechanicalUnit.GetPosition(CoordinateSystemType.World);
                    this.textPosition.Text = rdRobTarget.ToString();
                    //通过FillFromString，填充RAPID数据，这里字符串为要改写的新值 
                    rdRobTarget.FillFromString2(textPosition.Text);
                    //更改数据完成
                    rd.Value = rdRobTarget;
                }
                //}
                //else
                //{
                //    MessageBox.Show("Automatic mode is required to start execution from a remote client.");
                //}
            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("Mastership is held by another client." + ex.Message);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Unexpected error occurred: " + ex.Message);
            }
        }

        private void btnGripper_CheckedChanged_1(object sender, EventArgs e)
        {
            try
            {
                if (controller.OperatingMode == ControllerOperatingMode.Auto)
                {
                    using (Mastership m = Mastership.Request(controller.Rapid))
                    {
                        //SignalCollection signals = controller.IOSystem.GetSignals(IOFilterTypes.Output);
                        Signal doCloseClamp = controller.IOSystem.GetSignal("doCloseClamp");
                        if (doCloseClamp.Value == 0)
                        {
                            //将数字信号置位
                            ((DigitalSignal)doCloseClamp).Set();
                        }
                        else
                        {
                            //将数字信号复位
                            ((DigitalSignal)doCloseClamp).Reset();
                        }
                        this.textPosition.Text = "The signal doCloseClamp is " + doCloseClamp.Value.ToString();
                    }
                }
                else
                {
                    MessageBox.Show("Automatic mode is required to start execution from a remote client.");
                }
            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("Mastership is held by another client." + ex.Message);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Unexpected error occurred: " + ex.Message);
            }
        }
        /// <summary>
        /// 读flag
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                RapidData rd = controller.Rapid.GetRapidData("T_ROB1", "TestModule", "FlgFinish");
                //创建新的RAPID数据对象
                ABB.Robotics.Controllers.RapidDomain.Bool rdFlag = (ABB.Robotics.Controllers.RapidDomain.Bool)rd.Value;
                this.textPosition.Text = "FlgFinish is " + rdFlag.ToString();
            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("Mastership is held by another client." + ex.Message);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Unexpected error occurred: " + ex.Message);
            }
        }


        /// <summary>
        /// 改写flag
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void button3_Click(object sender, EventArgs e)
        {
            try
            {
                //if (controller.OperatingMode == ControllerOperatingMode.Auto)
                //{
                using (Mastership m = Mastership.Request(controller.Rapid))
                {
                    RapidData rd = controller.Rapid.GetRapidData("T_ROB1", "TestModule", "FlgFinish");
                    //创建新的RAPID数据对象
                    ABB.Robotics.Controllers.RapidDomain.Bool rdFlag = (ABB.Robotics.Controllers.RapidDomain.Bool)rd.Value;
                    if (rdFlag.ToBoolean())
                    {
                        //通过FillFromString，填充RAPID数据，这里字符串为要改写的新值 
                        rdFlag.FillFromString2("False");
                    }
                    else
                    {
                        //通过FillFromString，填充RAPID数据，这里字符串为要改写的新值 
                        rdFlag.FillFromString2("True");
                    }
                    //更改数据完成
                    rd.Value = rdFlag;
                    this.textPosition.Text = "FlgFinish changed into " + rdFlag.ToString();
                }
                //}
                //else
                //{
                //    MessageBox.Show("Automatic mode is required to start execution from a remote client.");
                //}
            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("Mastership is held by another client." + ex.Message);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Unexpected error occurred: " + ex.Message);
            }
        }

        /// <summary>
        /// 写变量
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void button4_Click(object sender, EventArgs e)
        {

            try
            {
                //if (controller.OperatingMode == ControllerOperatingMode.Auto)
                //{
                using (Mastership m = Mastership.Request(controller.Rapid))
                {
                    RapidData rd = controller.Rapid.GetRapidData("T_ROB1", "TestModule", "Angle");
                    //创建新的RAPID数据对象
                    ABB.Robotics.Controllers.RapidDomain.Num rdAngle = (ABB.Robotics.Controllers.RapidDomain.Num)rd.Value;
                    //通过FillFromString，填充RAPID数据，这里字符串为要改写的新值 
                    rdAngle.FillFromString2(this.textBox2.Text);
                    //更改数据完成
                    rd.Value = rdAngle;
                    this.textPosition.Text = "FlgFinish changed into " + rdAngle.ToString();
                }
                //}
                //else
                //{
                //    MessageBox.Show("Automatic mode is required to start execution from a remote client.");
                //}
            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("Mastership is held by another client." + ex.Message);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Unexpected error occurred: " + ex.Message);
            }
        }

        private void button5_Click(object sender, EventArgs e)
        {
            //创建终结点EndPoint
            IPAddress ip = System.Net.IPAddress.Parse("");

            //创建一个控制器扫描器的实例
            NetworkScanner scan = new NetworkScanner();
            NetworkScanner.AddRemoteController(ip);
            scan.Scan();
        }
        /// <summary>
        /// 读文件列表
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void buttonList_Click(object sender, EventArgs e)
        {
            UserAuthorizationSystem uas = controller.AuthenticationSystem;
            try
            {
                if (uas.CheckDemandGrant(Grant.LoadRapidProgram))
                {
                    taskload = controller.Rapid.GetTask("T_ROB1");

                    //Perform operation
                    string remoteDir = controller.FileSystem.RemoteDirectory;
                    Module[] info = taskload.GetModules();
                    this.textInfo.Text = "Modules number=" + info.Length.ToString();
                    foreach (Module msg in info)
                    {
                        this.textInfo.Text += "\r\n";
                        if (msg.IsSystem)
                            this.textInfo.Text += msg.Name + ".sys";
                        else
                            this.textInfo.Text += msg.Name + ".mod";
                    }
                }
                else MessageBox.Show("Authentic is wrong.");
            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("Mastership is held by another client." + ex.Message);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Unexpected error occurred: " + ex.Message);
            }
        }
        /// <summary>
        /// 读报警列表
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void buttonAlarm_Click(object sender, EventArgs e)
        {
            UserAuthorizationSystem uas = controller.AuthenticationSystem;
            try
            {
                if (uas.CheckDemandGrant(Grant.LoadRapidProgram))
                {
                    taskload = controller.Rapid.GetTask("T_ROB1");

                    Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("zh-cn");
                    ABB.Robotics.Controllers.EventLogDomain.EventLog log = controller.EventLog;
                    ABB.Robotics.Controllers.EventLogDomain.EventLogCategory cat;
                    cat = log.GetCategory(ABB.Robotics.Controllers.EventLogDomain.CategoryType.Common);
                    this.textInfo.Text = cat.Name + ":";
                    foreach (ABB.Robotics.Controllers.EventLogDomain.EventLogMessage msg in cat.Messages)
                    {
                        if (msg.Type == ABB.Robotics.Controllers.EventLogDomain.EventLogEntryType.Error)
                        {
                            this.textInfo.Text += "\r\n";
                            this.textInfo.Text += msg.Title;
                        }
                    }

                    //this.textInfo.Text += "\r\n";
                    //this.textInfo.Text += info[1].FullName;
                    //controller.FileSystem.GetFile("HOME://TestModule.mod");

                }
                else MessageBox.Show("Authentic is wrong.");
            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("Mastership is held by another client." + ex.Message);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Unexpected error occurred: " + ex.Message);
            }
        }
        /// <summary>
        /// 读文件内容到本地路径
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void buttonFile_Click(object sender, EventArgs e)
        {
            UserAuthorizationSystem uas = controller.AuthenticationSystem;
            try
            {
                if (uas.CheckDemandGrant(Grant.LoadRapidProgram))
                {
                    taskload = controller.Rapid.GetTask("T_ROB1");

                    controller.FileSystem.GetFile("HOME://MainModule.mod");
                }
                else MessageBox.Show("Authentic is wrong.");
            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("Mastership is held by another client." + ex.Message);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Unexpected error occurred: " + ex.Message);
            }
        }
        /// <summary>
        /// 读输出
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void button5_Click_1(object sender, EventArgs e)
        {
            Signal signal1 = controller.IOSystem.GetSignal("doCloseClamp");
            this.textPosition.Text = "doCloseClamp is " + signal1.Value.ToString();
        }
        /// <summary>
        /// 输出
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void button6_Click(object sender, EventArgs e)
        {
            Signal signal1 = controller.IOSystem.GetSignal("doCloseClamp");
            DigitalSignal sig = (DigitalSignal)signal1;
            if (sig.Value == 1)
            {
                sig.Reset();
            }
            else
            {
                sig.Set();
            }
        }
        /// <summary>
        /// 读输入
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void button7_Click(object sender, EventArgs e)
        {
            Signal signal1 = controller.IOSystem.GetSignal("DI_4");
            this.textPosition.Text = "DI_4 is " + signal1.Value.ToString();
        }
        #endregion
        bool MissionPause = false;
        bool MissionStop = false;
        private void button10_Click(object sender, EventArgs e)
        {
            if (controller == null || !controller.Connected || !timer_signalRefresh.Enabled)
            {
                MessageBox.Show("请先连接机器人控制器");
                return;
            }
            if (controller.OperatingMode != ControllerOperatingMode.Auto)
            {
                MessageBox.Show("请先切换到自动模式");
                return;
            }
            UserAuthorizationSystem uas = controller.AuthenticationSystem;
            try
            {
                if (uas.CheckDemandGrant(Grant.ExecuteRapid))
                {
                    if (controller.OperatingMode == ControllerOperatingMode.Auto)
                    {
                        //获取控制器的任务集合
                        tasks = controller.Rapid.GetTasks();
                        using (Mastership m = Mastership.Request(controller.Rapid))
                        {
                            //启动任务
                            //tasks[0].Start();
                            if ((MessageBox.Show(this, "是否重新开始任务？选否继续", "提示", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1).Equals(DialogResult.Yes)))
                            {
                                tasks[0].ResetProgramPointer();
                            }
                            else
                            {

                            }
                            controller.State = ControllerState.MotorsOn;
                            StartResult reslt = controller.Rapid.Start();
                            MissionStop = false;
                            //显示启动结果，进行测试
                            //MessageBox.Show(reslt.ToString());
                        }
                        lb_record_start.Text = DateTime.Now.ToString("yyyy-MM-dd HHH:mm:ss");
                        lb_record_yet.Text = "";
                        new Thread(() =>
                        {
                            Stopwatch sw = Stopwatch.StartNew();
                            try
                            {
                                while (!MissionStop)
                                {
                                    this.Invoke(new Action(() => { lb_record_yet.Text = (Math.Floor(sw.Elapsed.TotalMinutes)).ToString(); }));

                                    Thread.Sleep(5000);
                                }
                            }
                            catch (Exception)
                            {

                                // throw;
                            }

                        }).Start();
                    }
                    else
                    {
                        MessageBox.Show("Automatic mode is required to start execution from a remote client.");
                    }
                }
                else MessageBox.Show("Authentic is wrong.");

            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("Mastership is held by another client." + ex.Message);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Unexpected error occurred: " + ex.Message);
            }





        }

        private void button11_Click(object sender, EventArgs e)
        {
            if (controller == null || !controller.Connected || !timer_signalRefresh.Enabled)
            {
                MessageBox.Show("请先连接机器人控制器");
                return;
            }

            //string s1 = "StopManual";

            //try
            //{
            //    using (Mastership m = Mastership.Request(controller.Rapid))
            //    {
            //        taskload.SetProgramPointer(moduleload.Name, s1);
            //        //MessageBox.Show("程序指针已被设置到 " + s1);
            //    }
            //}
            //catch (Exception ex)
            //{
            //    MessageBox.Show(ex.ToString());
            //    throw;
            //}


            UserAuthorizationSystem uas = controller.AuthenticationSystem;
            try
            {
                if (uas.CheckDemandGrant(Grant.ExecuteRapid))
                {
                    if (controller.OperatingMode == ControllerOperatingMode.Auto)
                    {
                        tasks = controller.Rapid.GetTasks();
                        using (Mastership m = Mastership.Request(controller.Rapid))
                        {
                            //Perform operation
                            //controller.Rapid.Stop();
                            controller.Rapid.Stop(StopMode.Immediate);
                            MissionStop = true;
                            switchTool(false);

                        }

                    }
                    else
                    {
                        MessageBox.Show("Automatic mode is required to start execution from a remote client.");
                    }
                }
                else MessageBox.Show("Authentic is wrong.");

            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show("Mastership is held by another client." + ex.Message);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Unexpected error occurred: " + ex.Message);
            }
        }

        private void button14_Click(object sender, EventArgs e)
        {
            if (workObj == null)
            {
                MessageBox.Show("请先选择工件");
                return;
            }
            if ((MessageBox.Show(this, "确认翻转选中的工件吗？", "提示", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)).Equals(DialogResult.Yes))
            {
                int angle = int.Parse(workObj.Angle);
                if (angle == 30 || angle == 45)
                {
                    doRotate(angle);
                }
                else
                {
                    MessageBox.Show("工件角度异常！");
                }

            }
            else
            {

            }
        }

        private void button15_Click(object sender, EventArgs e)
        {
            if ((MessageBox.Show(this, "确认恢复工装到水平吗？", "提示", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)).Equals(DialogResult.Yes))
            {
                doRotate0();
            }
            else
            {

            }
        }
        void switchTool(bool c)
        {
            try
            {

                Signal signal1 = controller.IOSystem.GetSignal("Local_IO_0_DO12");
                DigitalSignal sig = (DigitalSignal)signal1;

                if (sig.Value == 1)
                {
                    if (!c)
                    {
                        sig.Reset();
                    }
                    else
                    {

                    }
                }
                else
                {
                    if (c)
                    {
                        sig.Set();
                    }
                    else
                    {

                    }
                }
            }
            catch (Exception)
            {

                throw;
            }
        }
        private void ucSwitchTool_Click(object sender, EventArgs e)
        {
            if (controller == null || !controller.Connected || !timer_signalRefresh.Enabled)
            {
                MessageBox.Show("信号丢失！请先连接机器人控制器");
                ucSwitchTool.Checked = !ucSwitchTool.Checked;
                return;
            }
            try
            {
                ucSwitchTool.Checked = !ucSwitchTool.Checked;
                Signal signal1 = controller.IOSystem.GetSignal("Local_IO_0_DO12");
                DigitalSignal sig = (DigitalSignal)signal1;

                if (sig.Value == 1)
                {

                    sig.Reset();
                }
                else
                {

                    sig.Set();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }
        }



        private void ucSwitchVacuum_Click(object sender, EventArgs e)
        {
            if (controller == null || !controller.Connected || !timer_signalRefresh.Enabled)
            {
                MessageBox.Show("请先连接机器人控制器");
                ucSwitchVacuum.Checked = !ucSwitchVacuum.Checked;
                return;
            }
            try
            {
                ucSwitchVacuum.Checked = !ucSwitchVacuum.Checked;
                Signal signal1 = controller.IOSystem.GetSignal("Local_IO_0_DO13");
                DigitalSignal sigon = (DigitalSignal)signal1;
                Signal signal2 = controller.IOSystem.GetSignal("Local_IO_0_DO16");
                DigitalSignal sigoff = (DigitalSignal)signal2;
                if (sigon.Value == 1)
                {

                    sigon.Reset();
                    sigoff.Set();
                }
                else
                {

                    sigoff.Reset();
                    sigon.Set();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }
        }

        private void ucSwitchMeshPush_Click(object sender, EventArgs e)
        {
            if (controller == null || !controller.Connected || !timer_signalRefresh.Enabled)
            {
                MessageBox.Show("请先连接机器人控制器");
                ucSwitchMeshPush.Checked = !ucSwitchMeshPush.Checked;
                return;
            }
            try
            {
                ucSwitchMeshPush.Checked = !ucSwitchMeshPush.Checked;
                Signal signal1 = controller.IOSystem.GetSignal("Local_IO_0_DO7");
                DigitalSignal sig = (DigitalSignal)signal1;

                if (sig.Value == 1)
                {

                    sig.Reset();
                }
                else
                {

                    sig.Set();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }
        }



        private void ucSwitchSucker_Click(object sender, EventArgs e)
        {
            if (controller == null || !controller.Connected || !timer_signalRefresh.Enabled)
            {
                MessageBox.Show("请先连接机器人控制器");
                ucSwitchSucker.Checked = !ucSwitchSucker.Checked;
                return;
            }
            try
            {
                ucSwitchSucker.Checked = !ucSwitchSucker.Checked;
                Signal signal1 = controller.IOSystem.GetSignal("Local_IO_0_DO11");
                DigitalSignal sig = (DigitalSignal)signal1;

                if (sig.Value == 1)
                {

                    sig.Reset();
                }
                else
                {

                    sig.Set();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }
        }

        private void ucSwitchSafedoor_Click(object sender, EventArgs e)
        {
            if (controller == null || !controller.Connected || !timer_signalRefresh.Enabled)
            {
                MessageBox.Show("请先连接机器人控制器");
                ucSwitchSafedoor.Checked = !ucSwitchSafedoor.Checked;
                return;
            }
            try
            {
                ucSwitchSafedoor.Checked = !ucSwitchSafedoor.Checked;
                Signal signal1 = controller.IOSystem.GetSignal("Local_IO_0_DO14");
                DigitalSignal sig = (DigitalSignal)signal1;

                //if (sig.Value == 1)
                //{
                //    sig.Reset();
                //    Thread.Sleep(200);
                //    sig.Set();
                //}
                //else
                //{

                sig.Set();
                Thread.Sleep(200);
                sig.Reset();
                //}
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }
        }

        private void button_chooseMod_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Title = "选择MOD文件";

            // 设置文件过滤器，这里只允许选择.mod文件  
            // 注意：每个过滤器描述后需要跟一个竖线（|），然后是文件扩展名，支持多个扩展名用分号（;）分隔  
            ofd.Filter = "MOD文件|*.mod";

            // 显示对话框  
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                // 如果用户点击了确定，则获取文件路径  
                string filePath = ofd.FileName;
                label47.Text = filePath;
                string content = File.ReadAllText(filePath);
                textBox3.Text = content;
            }


        }

        private void button_replace_Click(object sender, EventArgs e)
        {
            string content = textBox3.Text;
            string pattern = textBox1.Text;
            string replacement = pattern + "\r\n" +
            #region
 @"VAR num ret;
    CONST num TARGET_DIST:=-50;
    CONST num SCALE_FACTOR:=0.001;
    CONST num SCALE_FACTOR2:=3;
    VAR intnum intno1;
    VAR corrdescr hori_id;
    VAR corrdescr vert_id;
    VAR pos total_offset;
    VAR pos write_offset;
    VAR bool conFlag;
    VAR num errors:=0;
    VAR num integral:=0;
    VAR bool stopReadSensorsFlag:=FALSE;
    VAR num routineCount:=0;

    TRAP ReadSensors
        VAR num refVal;
        VAR num curVal:=-5.0;
        VAR num errorLast:=0;
        VAR num Kp:=0.00022;
        VAR num Ki:=0.00049;
        VAR num Kd:=0.0215;
        VAR num cur;
        refVal:=forceBase-forcepolish;
        curVal:=forceZ;
        cur:=curVal;
        errorLast:=errors;
        errors:=curVal-refVal;
        integral:=integral+errors;

        write_offset.x:=0;
        write_offset.y:=0;
        !write_offset.z:=(TARGET_DIST-forceZ)*SCALE_FACTOR*Abs(TARGET_DIST-forceZ)-SCALE_FACTOR2;
        curVal:=Kp*errors+Ki*integral+Kd*(errors-errorLast);
        !curVal:=0;
        write_offset.z:=-curVal;
        CorrWrite hori_id,write_offset;
        !TPWrite ""fz:""+NumToStr(cur,2)+"" err:""+NumToStr(errors,2)+"" bs:""+NumToStr(forceBase,2);
        !+"" ofs:""+NumToStr(-curVal,2)
        !Setup interrupt again
        IDelete intno1;
        IF stopReadSensorsFlag THEN
            CorrClear;
            errorLast:=0;
            integral:=0;
        ELSE
            CONNECT intno1 WITH ReadSensors;
            ITimer\single,0.01,intno1;
        ENDIF
    ENDTRAP

    FUNC num beforeTouch()
        avgCalFlag:=false;
        stopReadSensorsFlag:=FALSE;
        IDelete intno1;
        CorrCon hori_id;
        CONNECT intno1 WITH ReadSensors;
        ITimer\Single,0.01,intno1;
        RETURN 1;
    ENDFUNC

    FUNC num afterLeave()
        stopReadSensorsFlag:=TRUE;
        avgCalFlag:=TRUE;
        RETURN 1;
    ENDFUNC

PROC mesh()
    routineCount:=routineCount+1;
     IF routineCount=4 THEN
            routineCount:=0;
            !callRoutine3;
        ENDIF
ENDPROC";
            #endregion
            content = content.Replace(pattern, replacement);
            textBox3.Text = content;
            MessageBox.Show("完成");

        }

        private void button16_Click(object sender, EventArgs e)
        {


            string content = textBox3.Text;
            string pattern = textBox4.Text;
            string replacement = pattern + "()\r\n" +
         @"VAR num r:=0;
        forceZ:=forceBase;
        Tooldata_1:=intTooldata_1;
        conFlag:=TRUE;
        avgCalFlag:=FALSE;";
            content = content.Replace(pattern, replacement);
            textBox3.Text = content;
            MessageBox.Show("完成");
        }

        private void button17_Click(object sender, EventArgs e)
        {
            string content = textBox3.Text;
            // 使用String.Split方法，指定所有可能的换行符作为分隔符  
            // 注意：Split方法可以接受一个字符串数组作为参数  
            string[] ls = content.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);

            // 将结果转换为List<string>  
            List<string> lines = new List<string>(ls);

            bool notFirst_ProcVia_ = false;
            int lineIndex = 1;
            for (int i = 0; i < lines.Count - 1; i++)
            {
                if (lines[i].Contains("_ProcVia_"))
                {
                    if (notFirst_ProcVia_)
                    {
                        lines[i] = lines[i].Replace(" ;", "\\Corr;");
                    }
                    else
                    {
                        notFirst_ProcVia_ = true;
                        lines.Insert(i + 1, "r:=beforeTouch();!Line:" + lineIndex++);
                    }
                }
                else if (lines[i].Contains("_None_"))
                {
                    lines[i] = lines[i].Replace(" ;", "\\Corr;");
                }
                else if (lines[i].Contains("_ProcEnd_"))
                {
                    notFirst_ProcVia_ = false;
                    if (!lines[i - 1].Contains("MoveC"))
                    {
                        lines[i - 1] = lines[i - 1].Replace(";", "\\Corr;");
                    }

                    lines[i - 1] = lines[i - 1].Replace("customized_zone", "fine");
                    lines.Insert(i, "r:=afterLeave();");
                    i++;

                }
                else if (lines[i].Contains("_DepartStart_"))
                {
                    lines[i] += "mesh;";
                }
            }
            string result = string.Join(Environment.NewLine, lines.Select(item => item + Environment.NewLine));
            textBox3.Text = result;
            linesEnd = lines;
            MessageBox.Show("完成");
        }
        List<string> linesEnd;
        private void button18_Click(object sender, EventArgs e)
        {
            // 创建SaveFileDialog实例  
            SaveFileDialog saveFileDialog = new SaveFileDialog();

            // 设置对话框的标题  
            saveFileDialog.Title = "保存MOD文件";

            // 设置默认的文件名，包括扩展名（可选，如果需要的话）  
            // 注意：如果用户没有指定路径，这将作为文件名的一部分  
            saveFileDialog.FileName = "newfile.mod";

            // 设置文件过滤器，只允许选择.mod文件  
            saveFileDialog.Filter = "MOD文件 (*.mod)|*.mod";


            // 显示对话框  
            if (saveFileDialog.ShowDialog() == DialogResult.OK)
            {
                // 如果用户点击了保存，则获取文件路径  
                string filePath = saveFileDialog.FileName;
                using (StreamWriter writer = new StreamWriter(filePath))
                {
                    foreach (string line in linesEnd)
                    {
                        writer.WriteLine(line);
                    }
                }
                label48.Text = filePath;
                MessageBox.Show("完成");
            }
        }
        //        string path = "D:\\work\\dev\\2022\\11.打磨机器人\\工作站\\6700-544274_2024-06-17\\HOME\\Program\\Main_test\\测试\\Group_001_001_000.mod";
        //        string path2 = "D:\\work\\dev\\2022\\11.打磨机器人\\工作站\\6700-544274_2024-06-17\\HOME\\Program\\Main_test\\测试\\Group_001_001_000_xin.mod";
        //        string content = File.ReadAllText(path);
        //        string pattern = "IRB6700_150_320__04";
        //        string replacement = @"IRB6700_150_320__04
        //VAR num ret;
        //    CONST num TARGET_DIST:=-50;
        //    CONST num SCALE_FACTOR:=0.001;
        //    CONST num SCALE_FACTOR2:=3;
        //    VAR intnum intno1;
        //    VAR corrdescr hori_id;
        //    VAR corrdescr vert_id;
        //    VAR pos total_offset;
        //    VAR pos write_offset;
        //    VAR bool conFlag;
        //    VAR num errors:=0;
        //    VAR num integral:=0;
        //    VAR bool stopReadSensorsFlag:=FALSE;
        //    VAR num routineCount:=0;

        //    TRAP ReadSensors
        //        VAR num refVal;
        //        VAR num curVal:=-5.0;
        //        VAR num errorLast:=0;
        //        VAR num Kp:=0.00022;
        //        VAR num Ki:=0.00049;
        //        VAR num Kd:=0.0215;
        //        VAR num cur;
        //        refVal:=forceBase-forcepolish;
        //        curVal:=forceZ;
        //        cur:=curVal;
        //        errorLast:=errors;
        //        errors:=curVal-refVal;
        //        integral:=integral+errors;

        //        write_offset.x:=0;
        //        write_offset.y:=0;
        //        !write_offset.z:=(TARGET_DIST-forceZ)*SCALE_FACTOR*Abs(TARGET_DIST-forceZ)-SCALE_FACTOR2;
        //        curVal:=Kp*errors+Ki*integral+Kd*(errors-errorLast);
        //        !curVal:=0;
        //        write_offset.z:=-curVal;
        //        CorrWrite hori_id,write_offset;
        //        !TPWrite ""fz:""+NumToStr(cur,2)+"" err:""+NumToStr(errors,2)+"" bs:""+NumToStr(forceBase,2);
        //        !+"" ofs:""+NumToStr(-curVal,2)
        //        !Setup interrupt again
        //        IDelete intno1;
        //        IF stopReadSensorsFlag THEN
        //            CorrClear;
        //            errorLast:=0;
        //            integral:=0;
        //        ELSE
        //            CONNECT intno1 WITH ReadSensors;
        //            ITimer\single,0.01,intno1;
        //        ENDIF
        //    ENDTRAP

        //    FUNC num beforeTouch()
        //        avgCalFlag:=false;
        //        stopReadSensorsFlag:=FALSE;
        //        IDelete intno1;
        //        CorrCon hori_id;
        //        CONNECT intno1 WITH ReadSensors;
        //        ITimer\Single,0.01,intno1;
        //        RETURN 1;
        //    ENDFUNC

        //    FUNC num afterLeave()
        //        stopReadSensorsFlag:=TRUE;
        //        avgCalFlag:=TRUE;
        //        RETURN 1;
        //    ENDFUNC

        //PROC mesh()
        //    routineCount:=routineCount+1;
        //     IF routineCount=4 THEN
        //            routineCount:=0;
        //            !callRoutine3;
        //        ENDIF
        //ENDPROC";

        //        content = content.Replace(pattern, replacement);
        //            pattern = "Path_000_000_000";
        //            replacement = @"Path_000_000_000()
        //        VAR num r:=0;
        //        forceZ:=forceBase;
        //        Tooldata_1:=intTooldata_1;
        //        conFlag:=TRUE;
        //        avgCalFlag:=FALSE;";
        //            content = content.Replace(pattern, replacement);

        //            File.WriteAllText(path2, content);

        //            // 读取文件内容到列表中，每行一个元素  
        //            List<string> lines = new List<string>();
        //            using (StreamReader reader = new StreamReader(path2))
        //            {
        //                string line;
        //                while ((line = reader.ReadLine()) != null)
        //                {
        //                    lines.Add(line);
        //                }
        //            }
        //            bool notFirst_ProcVia_ = false;
        //int lineIndex = 1;
        //            for (int i = 0; i<lines.Count - 1; i++)
        //            {
        //                if (lines[i].Contains("_ProcVia_"))
        //                {
        //                    if (notFirst_ProcVia_)
        //                    {
        //                        lines[i] = lines[i].Replace(" ;", "\\Corr;");
        //                    }
        //                    else
        //                    {
        //                        notFirst_ProcVia_ = true;
        //                        lines.Insert(i + 1, "r:=beforeTouch();!Line:" + lineIndex++);
        //                    }
        //                }
        //                else if (lines[i].Contains("_ProcEnd_"))
        //                {
        //                    notFirst_ProcVia_ = false;
        //                    lines[i - 1] = lines[i - 1].Replace(";", "\\Corr;");
        //lines[i - 1] = lines[i - 1].Replace("customized_zone", "fine");
        //lines.Insert(i, "r:=afterLeave();");
        //                    i++;

        //                }
        //                else if (lines[i].Contains("_DepartStart_"))
        //                {
        //                    lines[i] += "mesh;";
        //                }
        //            }
        //            using (StreamWriter writer = new StreamWriter(path2))
        //            {
        //                foreach (string line in lines)
        //                {
        //                    writer.WriteLine(line);
        //                }
        //            }
    }
}