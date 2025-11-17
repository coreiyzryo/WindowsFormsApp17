using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AForge;
using AForge.Video;
using AForge.Video.DirectShow;
using ZXing;
using ZXing.Aztec;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using System.IO;

namespace WindowsFormsApp17
{
    public partial class ScanForm : Form
    {
        private MySqlConnection con = new MySqlConnection();
        private FilterInfoCollection CaptureDevice;
        private VideoCaptureDevice FinalFrame;
        public ScanForm()
        {
            InitializeComponent();
            con.ConnectionString = @"server=localhost;database=user_info;userid=root;password=;";
        }
        //string Gender;
        private void ScanForm_Load(object sender, EventArgs e)
        {
            CaptureDevice = new FilterInfoCollection(FilterCategory.VideoInputDevice);
            foreach (FilterInfo Device in CaptureDevice)
                comboBox1.Items.Add(Device.Name);

            if (comboBox1.Items.Count > 0)
                comboBox1.SelectedIndex = 0;

            FinalFrame = null;
            //Date and Time
            label2.Text = DateTime.Now.ToLongDateString();
            time_text.Text = DateTime.Now.ToLongTimeString();

        }
        private void button2_Click(object sender, EventArgs e)
        {
            try
            {
                StartCamera();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to start camera: " + ex.Message);
            }
        }

        private void StartCamera()
        // Safely start the selected camera
        {
            if (CaptureDevice == null || CaptureDevice.Count == 0)
            {
                MessageBox.Show("No camera devices found.");
                return;
            }

            if (comboBox1.SelectedIndex < 0 || comboBox1.SelectedIndex >= CaptureDevice.Count)
            {
                MessageBox.Show("Please select a camera from the dropdown.");
                return;
            }

            // If a camera is already running, stop it first
            StopCamera();

            FinalFrame = new VideoCaptureDevice(CaptureDevice[comboBox1.SelectedIndex].MonikerString);
            FinalFrame.NewFrame += FinalFrame_NewFrame;
            FinalFrame.Start();
        }
        // Safely stop camera and detach event
        private void StopCamera()
        {
            if (FinalFrame != null)
            {
                try
                {
                    if (FinalFrame.IsRunning)
                    {
                        FinalFrame.NewFrame -= FinalFrame_NewFrame;
                        FinalFrame.SignalToStop();
                        FinalFrame.WaitForStop();
                    }
                }
                catch
                {
                    // ignore stop errors
                }
                finally
                {
                    FinalFrame = null;
                }
            }
        }
        private void FinalFrame_NewFrame(object sender, NewFrameEventArgs eventArgs)
        {
            // Clone the frame and marshal to UI thread. Dispose previous image to avoid memory leak.
            try
            {
                Bitmap frame = (Bitmap)eventArgs.Frame.Clone();

                if (pictureBox2.InvokeRequired)
                {
                    pictureBox2.BeginInvoke(new Action(() =>
                    {
                        var old = pictureBox2.Image;
                        pictureBox2.Image = frame;
                        old?.Dispose();
                    }));
                }
                else
                {
                    var old = pictureBox2.Image;
                    pictureBox2.Image = frame;
                    old?.Dispose();
                }
            }
            catch
            {
                // ignore frame errors (camera glitches)
            }
        }
        

        private void ScanForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            StopCamera();

            // dispose picturebox images to release file handles
            try
            {
                var img1 = pictureBox1.Image;
                pictureBox1.Image = null;
                img1?.Dispose();
            }
            catch { }

            try
            {
                var img2 = pictureBox2.Image;
                pictureBox2.Image = null;
                img2?.Dispose();
            }
            catch { }
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            BarcodeReader reader = new BarcodeReader();
            Result result = null;

            // avoid exceptions when pictureBox2.Image is null
            if (pictureBox2.Image == null)
                return;

            try
            {
                // clone image for decoding to avoid cross-thread access
                Bitmap bmp;
                lock (pictureBox2)
                {
                    bmp = pictureBox2.Image == null ? null : new Bitmap(pictureBox2.Image);
                }
                if (bmp == null)
                    return;

                try
                {
                    result = reader.Decode(bmp);
                }
                finally
                {
                    bmp.Dispose();
                }

                if (result == null)
                    return;

                string decoded = result.Text?.Trim();
                if (!string.IsNullOrEmpty(decoded))
                {
                    ID_text.Text = decoded;
                    con.Open();
                    MySqlCommand coman = new MySqlCommand();
                    coman.Connection = con;
                    coman.CommandText = "select * from  registration_tb  where ID Like'%" + ID_text.Text + "%'";
                    MySqlDataReader dr = coman.ExecuteReader();
                    if (dr.Read())
                    {
                        Name_text.Text = dr["Name"].ToString();
                        Fname_text.Text = dr["FatherName"].ToString();
                        Email_text.Text = dr["EmailAddress"].ToString();
                        Dateofbirth_text.Text = dr["DateOfBirth"].ToString();
                        Class_text.Text = dr["Class"].ToString();
                        Phone_text.Text = dr["PhoneNumber"].ToString();
                        gender_text.Text = dr["Gender"].ToString();
                        if (dr["Photo"] != DBNull.Value)
                        {
                            byte[] img = ((byte[])dr["Photo"]);
                            MemoryStream ms = new MemoryStream(img);
                            var old = pictureBox1.Image;
                            pictureBox1.Image = Image.FromStream(ms);
                            old?.Dispose();
                        }
                    }
                    dr.Close();
                    con.Close();

                    timer2.Start();
                    MessageBox.Show("Data Save Successfull !");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error " + ex);
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            timer1.Start();
        }

        

        private void Name_text_TextChanged(object sender, EventArgs e)
        {
            MySqlCommand coman = new MySqlCommand();
            coman.Connection = con;
            try
            {
                if (Name_text.Text.Length > 0)
                {
                    MessageBox.Show("OK");
                    MemoryStream ms = new MemoryStream();
                    if (pictureBox1.Image != null)
                        pictureBox1.Image.Save(ms, System.Drawing.Imaging.ImageFormat.Jpeg);
                    byte[] Photo = new byte[ms.Length];
                    ms.Position = 0;
                    ms.Read(Photo, 0, Photo.Length);

                    con.Open();
                    coman.Connection = con;
                    coman.CommandText = "insert into attendance_tbl (ID,Name,FatherName,EmailAddress,DateOfBirth,Class,PhoneNumber,Gender,InTime,Photo) values('" + ID_text.Text + " ', ' " + Name_text.Text + " ',' " + Fname_text.Text + " ',' " + Email_text.Text + " ','" + Dateofbirth_text.Text + "','" + Class_text.Text + "','" + Phone_text.Text + "','" + gender_text + "','" + time_text.Text + "',@photo)";
                    coman.Parameters.AddWithValue("@photo", Photo);
                    coman.ExecuteNonQuery();
                    con.Close();
                    MessageBox.Show("Data Save Successfull !");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error " + ex);
            }
        }

        private void gender_text_TextChanged(object sender, EventArgs e)
        {
           
        }

        private void timer2_Tick(object sender, EventArgs e)
        {
            try
            {
                //MessageBox.Show("OK");
                MemoryStream ms = new MemoryStream();
                if (pictureBox1.Image != null)
                    pictureBox1.Image.Save(ms, System.Drawing.Imaging.ImageFormat.Jpeg);
                byte[] Photo = new byte[ms.Length];
                ms.Position = 0;
                ms.Read(Photo, 0, Photo.Length);

                con.Open();
                MySqlCommand coman = new MySqlCommand();
                coman.Connection = con;
                coman.CommandText = "insert into attendance_tbl (ID,Name,FatherName,EmailAddress,DateOfBirth,Class,PhoneNumber,Gender,InTime,Photo) values('" + ID_text.Text + " ', ' " + Name_text.Text + " ',' " + Fname_text.Text + " ',' " + Email_text.Text + " ','" + Dateofbirth_text.Text + "','" + Class_text.Text + "','" + Phone_text.Text + "','" + gender_text.Text + "','" + time_text.Text + "',@photo)";
                coman.Parameters.AddWithValue("@photo", Photo);
                coman.ExecuteNonQuery();
                con.Close();
                MessageBox.Show("Data Save Successfull !");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error " + ex);
            }
        }
    }
}
