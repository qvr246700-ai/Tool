using PCSDK.Entity;
using PCSDK.Tools;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace PCSDK
{
    public partial class Frm_ChooseWorkobj : Form
    {
        DataTable dt;
        public WorkObj workObj;
        private WorkObj _workObj;
        public Frm_ChooseWorkobj()
        {
            InitializeComponent();
        }

        private void Frm_ChooseWorkobj_Load(object sender, EventArgs e)
        {
            lodaWorkObj();
            
        }
        void lodaWorkObj()
        {
            dataGridView1.Rows.Clear();
            dt = new DataTable();
            using (SQLiteConnection conn = new SQLiteConnection(config.DataSource))
            {
                using (SQLiteCommand cmd = new SQLiteCommand())
                {
                    conn.Open();
                    cmd.Connection = conn;

                    SQLiteHelper sh = new SQLiteHelper(cmd);

                    try
                    {
                        dt = sh.Select("select * from WorkObj where IsDeleted=0");
                        if (dt.Rows.Count > 0)
                        {
                            for (int i = 0; i < dt.Rows.Count; i++)
                            {
                                Image img = ConverterTool.Base64ToImage(dt.Rows[i]["Avatar"].ToString());
                                dataGridView1.Rows.Add(i + 1, dt.Rows[i]["Name"], dt.Rows[i]["PathName"], dt.Rows[i]["ForcePolish"], dt.Rows[i]["Mesh"], dt.Rows[i]["Angle"], img);
                            }
                        }
                        else
                        {
                            MessageBox.Show("工件库为空，请添加！");
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.ToString());
                    }

                    conn.Close();
                }
            }
            dataGridView1.ClearSelection();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (dt != null && dataGridView1.SelectedRows.Count > 0)
            {
                workObj = _workObj;
                Close();
            }
            else
            {
                MessageBox.Show("请先选择工件！");
            }
        }




        private void 删除ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if ((MessageBox.Show(this, "确认删除选中的工件吗？", "提示", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)).Equals(DialogResult.Yes))
            {
                using (SQLiteConnection conn = new SQLiteConnection(config.DataSource))
                {
                    using (SQLiteCommand cmd = new SQLiteCommand())
                    {
                        conn.Open();
                        cmd.Connection = conn;

                        SQLiteHelper sh = new SQLiteHelper(cmd);

                        try
                        {
                            var dicData = new Dictionary<string, object>();
                            dicData["IsDeleted"] =1;
                            
                            var dicCond = new Dictionary<string, object>();
                            dicCond["Id"] = _workObj.Id;

                            sh.Update("WorkObj", dicData, dicCond);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(ex.ToString());
                        }

                        conn.Close();
                    }
                }
                MessageBox.Show("删除成功！");
                lodaWorkObj();
                
            }
            else
            {
                //MessageBox.Show("false");
            }
            
            
        }

        private void 新建ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Frm_WorkObj fw = new Frm_WorkObj(false);
            fw.ShowDialog();
            lodaWorkObj();
        }

        private void 编辑ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Frm_WorkObj fw = new Frm_WorkObj(true);
            fw.workObj = _workObj;
            fw.ShowDialog();
            lodaWorkObj();

        }

        private void contextMenuStrip1_Opening(object sender, CancelEventArgs e)
        {

        }

        private void dataGridView1_MouseClick(object sender, MouseEventArgs e)
        {
            DataGridView.HitTestInfo hitTestInfo = dataGridView1.HitTest(e.X, e.Y);
            if (hitTestInfo.Type == DataGridViewHitTestType.Cell)
            {
                if (dt != null && hitTestInfo.RowIndex >= 0)
                {
                    string Name = dataGridView1.Rows[hitTestInfo.RowIndex].Cells["wobj"].Value.ToString();
                    foreach (DataRow item in dt.Rows)
                    {
                        if (item["Name"].ToString() == Name)
                        {
                            _workObj = new WorkObj()
                            {
                                Id = int.Parse(item[0].ToString()),
                                Name = item[1].ToString(),
                                PathName = item[2].ToString(),
                                Mesh = item[3].ToString(),
                                Avatar = item[4].ToString(),
                                Angle = item[5].ToString(),
                                ForcePolish = item[6].ToString(),
                                IsDeleted = 0
                            };
                        }
                    }
                }

                dataGridView1.ClearSelection();
                dataGridView1.Rows[hitTestInfo.RowIndex].Selected = true;

                if (e.Button == MouseButtons.Right)
                {
                    编辑ToolStripMenuItem.Visible = true;
                    删除ToolStripMenuItem.Visible = true;
                    contextMenuStrip1.Show(dataGridView1, e.Location);
                }

            }
            else
            {
                if (e.Button == MouseButtons.Right)
                {
                    编辑ToolStripMenuItem.Visible = false;
                    删除ToolStripMenuItem.Visible = false;
                    contextMenuStrip1.Show(dataGridView1, e.Location);
                }

            }
        }
    }
}
