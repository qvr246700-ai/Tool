using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PCSDK.Tools
{
    class ConverterTool
    {
        /// <summary>
        /// 将文件转换成byte[] 数组
        /// </summary>
        /// <param name="fileUrl">文件路径文件名称</param>
        /// <returns>byte[]</returns>
        public static byte[] GetFileData(string fileUrl)
        {
            FileStream fs = new FileStream(fileUrl, FileMode.Open, FileAccess.Read);
            try
            {
                byte[] buffur = new byte[fs.Length];
                fs.Read(buffur, 0, (int)fs.Length);

                return buffur;
            }
            catch (Exception ex)
            {
                //MessageBoxHelper.ShowPrompt(ex.Message);
                return null;
            }
            finally
            {
                if (fs != null)
                {

                    //关闭资源
                    fs.Close();
                }
            }
        }

        /// <summary>
        /// 字节数组转base64字符串
        /// </summary>
        /// <param name="pdfpath"></param>
        /// <returns></returns>
        public static string BytesTobase64String(byte[] bt)
        {
            string result = "";
            try
            {
                result = Convert.ToBase64String(bt);
            }
            catch (Exception e)
            {

            }
            return result;
        }
        /// <summary>
        /// base64字符串转文件
        /// </summary>
        /// <param name="base64"></param>
        /// <param name="path"></param>
        /// <returns></returns>
        public static bool base64StringToFile(string base64, string path)
        {
            BinaryWriter writer = new BinaryWriter(File.Open(path, FileMode.Create));
            bool result = false;
            try
            {
                byte[] sPDFDecoded = Convert.FromBase64String(base64);

                writer.Write(sPDFDecoded);
                result = true;
                writer.Close();
            }
            catch (Exception e)
            {
                writer.Close();
            }
            return result;
        }
        /// <summary>
        /// 图片转base64
        /// </summary>
        /// <param name="imagePath"></param>
        /// <returns></returns>
        public static string ImageToBase64(string imagePath)
        {
            using (Image image = Image.FromFile(imagePath))
            {
                using (MemoryStream ms = new MemoryStream())
                {
                    image.Save(ms, image.RawFormat);
                    byte[] imageBytes = ms.ToArray();
                    return Convert.ToBase64String(imageBytes);
                }
            }
        }
        /// <summary>
        /// 图片转base64
        /// </summary>
        /// <param name="imagePath"></param>
        /// <returns></returns>
        public static string ImageToBase64(Image image)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                image.Save(ms, image.RawFormat);
                byte[] imageBytes = ms.ToArray();
                return Convert.ToBase64String(imageBytes);
            }

        }
        /// <summary>
        /// base64转image
        /// </summary>
        /// <param name="base64"></param>
        /// <returns></returns>
        public static Image Base64ToImage(string base64)
        {
            base64 = base64.Replace("data:image/png;base64,", "").Replace("data:image/jgp;base64,", "").Replace("data:image/jpg;base64,", "").Replace("data:image/jpeg;base64,", "");//将base64头部信息替换
            byte[] bytes = Convert.FromBase64String(base64);
            MemoryStream memStream = new MemoryStream(bytes);
            Image mImage = Image.FromStream(memStream);
            return mImage;
        }
    }
}
