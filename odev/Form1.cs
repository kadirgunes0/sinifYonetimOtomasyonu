using MySqlConnector;
using System;
using System.Windows.Forms;

namespace odev
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        //loginden sonra string[] olarak döndürcek
        private string[] GetUserInfo(string tablo, string user, string pass)
        {
            using (var conn = DbHelper.GetConnection())
            {
                string sql = "";

                // Giriş yapan öğrenciyse öğrenciye özel sütunları çek
                if (tablo == "students")
                {
                    sql = $@"SELECT s.name, s.surname, s.username, s.birth_date, s.parent_phone, s.class_id, c.class_name 
                    FROM students s 
                    INNER JOIN classes c ON s.class_id = c.class_id 
                    WHERE s.username = @u AND s.password = @p";
                }
                // Giriş yapan öğretmense öğretmene özel sütunları çek
                else if (tablo == "teachers")
                {
                    // birth_date ve phone_number eklendi
                    sql = "SELECT name_surname, username, branch, teacher_id, birth_date, phone_number, email " +
          "FROM teachers WHERE username = @u AND password = @p";
                }

                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@u", user);
                cmd.Parameters.AddWithValue("@p", pass);

                try
                {
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            if (tablo == "students")
                            {
                                return new string[] {
                            reader["name"].ToString() + " " + reader["surname"].ToString(), // 0
                            reader["username"].ToString(),                                   // 1
                            reader["class_name"].ToString(),                                 // 2
                            reader["birth_date"].ToString(),                                 // 3
                            reader["parent_phone"].ToString(),                               // 4
                            reader["class_id"].ToString()                                    // 5
                        };
                            }
                            else // Öğretmen dizisi oluşturma
                            {
                                return new string[] {
        reader["name_surname"].ToString(), // 0
        reader["username"].ToString(),                                   // 1
        reader["branch"].ToString(),                                     // 2
        reader["teacher_id"].ToString(),                                 // 3
        reader["birth_date"] != DBNull.Value ? Convert.ToDateTime(reader["birth_date"]).ToShortDateString() : "---", // 4
        reader["phone_number"].ToString(),                               // 5
        reader["email"].ToString()                                       // 6 (Email - label10 için)
    };
                            }
                        }
                        }
                    
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Giriş Hatası: " + ex.Message);
                }
                return null;
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            ogrenci_buton.Enabled = false;
            ogretmen_buton.Enabled = true;
        }

        private void ogrenci_buton_Click(object sender, EventArgs e)
        {
            ogrenci_buton.Enabled = false;
            ogretmen_buton.Enabled = true;
        }

        private void ogretmen_buton_Click(object sender, EventArgs e)
        {
            ogrenci_buton.Enabled = true;
            ogretmen_buton.Enabled = false;
        }

        private void login_Click(object sender, EventArgs e)
        {
            string kullaniciAdi = usernameTXT.Text;
            string sifre = passwordTXT.Text;
            string tabloAdi = "";

            // Buton durumuna göre tablo seçimi
            if (ogretmen_buton.Enabled == false)
                tabloAdi = "teachers";
            else
                tabloAdi = "students";

            // Verileri almayı dene
            string[] userData = GetUserInfo(tabloAdi, kullaniciAdi, sifre);

            if (userData != null)
            {
                MessageBox.Show($"Giriş Başarılı! Hoş geldin {userData[1]}");

                if (tabloAdi == "students")
                {
                    // Diziyi Form2'ye (student_main) gönderiyoruz
                    student_main ogrenciAnaSayfa = new student_main(userData);
                    ogrenciAnaSayfa.Show();
                    this.Hide();
                }
                else if (tabloAdi == "teachers")
                {
                    // ÖĞRETMEN PANELİNE GEÇİŞ
                    bilgiGuncelle tm = new bilgiGuncelle(userData);
                    tm.Show();
                    this.Hide();
                }
                else
                {
                    //teacher main screen
                    MessageBox.Show("Öğretmen paneli henüz hazır değil.");
                }
            }
            else
            {
                MessageBox.Show("Kullanıcı adı veya şifre hatalı!");
            }
        }

        private void label4_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Sınıf öğretmeninize danışınız");
        }
    }
}