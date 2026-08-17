using PCSDK.Entity;
using PCSDK.Tools;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PCSDK
{
    public partial class Frm_WorkObj : Form
    {
        bool _isEdit = false;

        public WorkObj workObj;

        public Frm_WorkObj(bool isEdit)
        {
            InitializeComponent();
            comboBox1.SelectedIndex = 0;
            comboBox2.SelectedIndex = 0;

            _isEdit = isEdit;
        }

        private void Frm_WorkObj_Load(object sender, EventArgs e)
        {
            if (_isEdit)
            {
                textBox1.Text = workObj.Name;
                textBox4.Text = workObj.ForcePolish;
                textBox2.Text = workObj.PathName;
                comboBox1.Text = workObj.Mesh;
                comboBox2.Text = workObj.Angle;

                Image image = ConverterTool.Base64ToImage(workObj.Avatar);
                pictureBox1.Image = image;
            }
            else
            {

            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(textBox1.Text))
            {
                return;
            }
            if (string.IsNullOrEmpty(textBox4.Text))
            {
                return;
            }
            string avatarData = ConverterTool.ImageToBase64(pictureBox1.Image);
            if (_isEdit)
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
                            dicData["Name"] = textBox1.Text;
                            dicData["Mesh"] = comboBox1.Text;
                            dicData["Angle"] = comboBox2.Text;
                            dicData["ForcePolish"] = textBox4.Text;
                            dicData["PathName"] = textBox2.Text;
                            dicData["Avatar"] = avatarData;
                            var dicCond = new Dictionary<string, object>();
                            dicCond["Id"] = workObj.Id;

                            sh.Update("WorkObj", dicData, dicCond);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(ex.ToString());
                        }

                        conn.Close();
                    }
                }
            }
            else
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
                            DataTable dt = sh.Select("select * from WorkObj where IsDeleted=0 and Name='" + textBox1.Text + "'");
                            if (dt.Rows.Count > 0)
                            {
                                MessageBox.Show("工件名重复！");
                                conn.Close();
                                return;
                            }
                            else
                            {
                                var d = new Dictionary<string, object>();
                                d["Name"] = textBox1.Text;
                                d["Mesh"] = comboBox1.Text;
                                d["Angle"] = comboBox2.Text;
                                d["ForcePolish"] = textBox4.Text;
                                d["PathName"] = textBox2.Text;
                                d["Avatar"] = avatarData;
                                d["IsDeleted"] = 0;
                                sh.Insert("WorkObj", d);
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(ex.ToString());
                        }

                        conn.Close();
                    }
                }
            }
            Close();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.InitialDirectory = "c:\\";
            ofd.Filter = "图片 |*.gif;*.jpg;*.jpeg;*.bmp;*.png;";
            ofd.Multiselect = false;

            if (ofd.ShowDialog().Equals(DialogResult.OK))
            {

                pictureBox1.Image = Image.FromFile(ofd.FileName);
            }
        }
    }
}
