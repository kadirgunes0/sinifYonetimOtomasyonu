using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace odev
{
    public partial class bilgiGuncelle : Form
    {
        private string[] hocaVerileri;

        public bilgiGuncelle(string[] gelenDizi)
        {
            InitializeComponent();
            this.hocaVerileri = gelenDizi;
        }
        private void ListViewHazirla()
        {
            listView1.View = View.Details;
            listView1.FullRowSelect = true;
            listView1.GridLines = true;
            listView1.Columns.Clear();

            // Sütun başlıkları ve genişlikleri
            listView1.Columns.Add("Tarih", 90);
            listView1.Columns.Add("Saat", 70);
            listView1.Columns.Add("Sınıf", 70);
            listView1.Columns.Add("Öğrenci Adı Soyadı", 150);
            listView1.Columns.Add("Durum", 80);
        }
        private void textBoxHazirla()
        {
            txtAdSoyad.Enabled = false;
            txtKullaniciAdi.Enabled = false;
            txtTelefon.Enabled = false;
            txtDogumTarihi.Enabled = false;
            txtBrans.Enabled = false;
            txtEmail.Enabled = false;
        }
        private void YoklamaListele(string seciliSinifId = null)
        {
            listView1.Items.Clear();
            using (var conn = DbHelper.GetConnection())
            {
                // ER diyagramındaki attendance tablosunu merkez alıyoruz
                string sql = @"
            SELECT 
                s.name, 
                s.surname, 
                c.class_name, 
                a.date, 
                a.start_time, 
                a.status 
            FROM attendance AS a
            INNER JOIN students AS s ON a.student_id = s.student_id
            INNER JOIN classes AS c ON a.class_id = c.class_id
            WHERE 1=1";

                // Eğer sınıf ID gelmişse sadece o sınıfı filtrele
                if (!string.IsNullOrEmpty(seciliSinifId))
                {
                    sql += " AND a.class_id = @cid";
                }

                sql += " ORDER BY a.date DESC, a.start_time DESC";

                MySqlCommand cmd = new MySqlCommand(sql, conn);
                if (!string.IsNullOrEmpty(seciliSinifId))
                {
                    cmd.Parameters.AddWithValue("@cid", seciliSinifId);
                }

                try
                {
                    conn.Open();
                    MySqlDataReader dr = cmd.ExecuteReader();
                    while (dr.Read())
                    {
                        ListViewItem item = new ListViewItem(Convert.ToDateTime(dr["date"]).ToString("dd.MM.yyyy"));
                        item.SubItems.Add(dr["start_time"].ToString());
                        item.SubItems.Add(dr["class_name"].ToString());
                        item.SubItems.Add($"{dr["name"]} {dr["surname"]}");
                        item.SubItems.Add(dr["status"].ToString());
                        listView1.Items.Add(item);
                    }
                }
                catch (Exception ex) { MessageBox.Show("Hata: " + ex.Message); }
            }
        }

        private void LoadTeacherClasses(string tId)
        {
            using (var conn = DbHelper.GetConnection())
            {
                // Öğretmenin schedules tablosunda dersi olan benzersiz sınıfları getirir
                string sql = @"SELECT DISTINCT c.class_id, c.class_name 
                       FROM schedules sch 
                       INNER JOIN classes c ON sch.class_id = c.class_id 
                       WHERE sch.teacher_id = @tid";

                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@tid", tId);

                try
                {
                    conn.Open();
                    MySqlDataReader reader = cmd.ExecuteReader();

                    comboBox1.Items.Clear();

                    while (reader.Read())
                    {
                        // ID'yi Key, Sınıf Adını Value olarak ekliyoruz
                        comboBox1.Items.Add(new KeyValuePair<string, string>(
                            reader["class_id"].ToString(),
                            reader["class_name"].ToString()
                        ));
                    }

                    // Görünüm ayarları
                    comboBox1.DisplayMember = "Value"; // Ekranda sınıf adı yazar
                    comboBox1.ValueMember = "Key";     // Arka planda ID tutulur
                }
                catch (Exception ex) { MessageBox.Show("Sınıf listesi yüklenemedi: " + ex.Message); }
            }
        }
        private void btnYoklamaKaydet_Click(object sender, EventArgs e)
        {
            if (comboBox1.SelectedItem == null) { MessageBox.Show("Sınıf seçin!"); return; }
            var selectedClass = (KeyValuePair<string, string>)comboBox1.SelectedItem;
            string classId = selectedClass.Key;

            string teacherId = hocaVerileri[3];
            string bugun = DateTime.Now.ToString("yyyy-MM-dd");
            using (var conn = DbHelper.GetConnection())
            {
                try
                {
                    conn.Open();

                    for (int i = 0; i < checkedListBox1.Items.Count; i++)
                    {
                        string satir = checkedListBox1.Items[i].ToString();
                        int bas = satir.IndexOf('[') + 1;
                        int bit = satir.IndexOf(']');
                        string sId = satir.Substring(bas, bit - bas);
                        int durumSayi = checkedListBox1.GetItemChecked(i) ? 1 : 0;
                        int seciliDersId = 1;
                        string dersSaati = "09:00:00";

                        string sql = @"INSERT INTO attendance (student_id, class_id, teacher_id, lesson_id, start_time, date, status) 
               VALUES (@sid, @cid, @tid, @lid, @stime, @date, @status)";

                        MySqlCommand cmd = new MySqlCommand(sql, conn);
                        cmd.Parameters.AddWithValue("@sid", sId);
                        cmd.Parameters.AddWithValue("@cid", classId);
                        cmd.Parameters.AddWithValue("@tid", teacherId);
                        cmd.Parameters.AddWithValue("@lid", seciliDersId);    // BU SATIR EKSİK OLMAMALI!
                        cmd.Parameters.AddWithValue("@stime", dersSaati);     // BU SATIR EKSİK OLMAMALI!
                        cmd.Parameters.AddWithValue("@date", bugun);
                        cmd.Parameters.AddWithValue("@status", durumSayi);

                        cmd.ExecuteNonQuery();
                    }
                    MessageBox.Show("Yoklama başarıyla kaydedildi!");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Veritabanı hatası: " + ex.Message);
                }
            }
        }

        private void comboBox1_SelectedIndexChanged_1(object sender, EventArgs e)
        {
            if (comboBox1.SelectedItem == null) return;

            // Seçilen öğeyi KeyValuePair tipine geri döndürüp ID'sini alıyoruz
            var selectedClass = (KeyValuePair<string, string>)comboBox1.SelectedItem;
            string selectedClassId = selectedClass.Key;

            // Bu ID'ye göre öğrencileri getir
            LoadStudentsToCheckedList(selectedClassId);
            YoklamaListele(selectedClassId);
        }

        private void teacher_main_Load_1(object sender, EventArgs e)
        {
            if (hocaVerileri != null && hocaVerileri.Length >= 7)
            {
                // Karışıklığı gideren doğru eşleştirmeler:
                txtAdSoyad.Text = hocaVerileri[0];      // isim-soyisim
                txtKullaniciAdi.Text = hocaVerileri[1]; // Kullanıcı Adı
                txtBrans.Text = hocaVerileri[2];        // Burası "Branşı" TextBox'ı olmalı (Görseldeki Doğum Tarihi etiketi yanı)
                txtDogumTarihi.Text = hocaVerileri[4];  // Burası "Doğum Tarihi" TextBox'ı olmalı (Görseldeki Sınıfı etiketi yanı)
                txtTelefon.Text = hocaVerileri[5];      // Tel
                txtEmail.Text = hocaVerileri[6];        // e-mail
                // Sınıf listesini yüklemek için teacher_id'yi gönderiyoruz (Index 3)
                LoadTeacherClasses(hocaVerileri[3]);
            }
            ListViewHazirla();
            YoklamaListele();
            textBoxHazirla();
        }

        private void butonYoklamaKaydet_Click(object sender, EventArgs e)
        {
            if (comboBox1.SelectedItem == null) { MessageBox.Show("Lütfen sınıf seçin!"); return; }

            var selectedClass = (KeyValuePair<string, string>)comboBox1.SelectedItem;
            string classId = selectedClass.Key;
            string teacherId = hocaVerileri[3];
            string bugun = DateTime.Now.ToString("yyyy-MM-dd");

            using (var conn = DbHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    // Kaç kişinin kaydedildiğini saymak için bir değişken
                    int kayitSayisi = 0;

                    for (int i = 0; i < checkedListBox1.Items.Count; i++)
                    {
                        string satir = checkedListBox1.Items[i].ToString();
                        int bas = satir.IndexOf('[') + 1;
                        int bit = satir.IndexOf(']');
                        string sId = satir.Substring(bas, bit - bas);

                        // Burada tanımlıyoruz:
                        string durumMetni = checkedListBox1.GetItemChecked(i) ? "Geldi" : "Gelmedi";

                        string sql = @"INSERT INTO attendance (student_id, class_id, teacher_id, lesson_id, start_time, date, status) 
                               VALUES (@sid, @cid, @tid, @lid, @stime, @date, @status)
                               ON DUPLICATE KEY UPDATE status = @status";

                        MySqlCommand cmd = new MySqlCommand(sql, conn);

                        cmd.Parameters.AddWithValue("@sid", sId);
                        cmd.Parameters.AddWithValue("@cid", classId);
                        cmd.Parameters.AddWithValue("@tid", teacherId);
                        cmd.Parameters.AddWithValue("@lid", 1);           // Sabit 1 verdik (Hata almamak için)
                        cmd.Parameters.AddWithValue("@stime", "09:00:00"); // Sabit saat verdik
                        cmd.Parameters.AddWithValue("@date", bugun);
                        cmd.Parameters.AddWithValue("@status", durumMetni); // "Geldi" veya "Gelmedi" gidiyor

                        cmd.ExecuteNonQuery();
                        kayitSayisi++;
                    }
                    MessageBox.Show(kayitSayisi + " öğrencinin yoklaması başarıyla işlendi.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Hata Detayı: " + ex.Message);
                }
            }
            try
            {
                YoklamaListele(classId);
                MessageBox.Show("Yoklama kaydedildi ve liste güncellendi.");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }
        private void LoadStudentsToCheckedList(string cId)
        {
            using (var conn = DbHelper.GetConnection())
            {
                // Seçilen sınıfın öğrencilerini çek
                string sql = "SELECT student_id, name, surname FROM students WHERE class_id = @cid";
                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@cid", cId);

                try
                {
                    conn.Open();
                    MySqlDataReader reader = cmd.ExecuteReader();

                    checkedListBox1.Items.Clear(); // Önceki listeden kalanları temizle

                    while (reader.Read())
                    {
                        string id = reader["student_id"].ToString();
                        string adSoyad = reader["name"].ToString() + " " + reader["surname"].ToString();

                        // Kaydetme sırasında ID'yi kolay çekmek için köşeli parantez kullandık
                        checkedListBox1.Items.Add($"[{id}] {adSoyad}");
                    }
                }
                catch (Exception ex) { MessageBox.Show("Öğrenci listesi hatası: " + ex.Message); }
            }
        }

        private void ogrenci_duzenle_Click(object sender, EventArgs e)
        {
            student_edit st = new student_edit();
            st.Show();
            this.Hide();
        }

        private void ogretmenDuzenle_Click(object sender, EventArgs e)
        {
            teacher_edit teacher = new teacher_edit();
            teacher.Show();
            this.Hide();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            txtAdSoyad.Enabled = true;
            txtKullaniciAdi.Enabled = true;
            txtTelefon.Enabled = true;
            txtDogumTarihi.Enabled = true;
            txtBrans.Enabled = true;
            txtEmail.Enabled = true;
        }

        private void bilgiGuncelleKaydet_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtAdSoyad.Text)) return;

            using (var conn = DbHelper.GetConnection())
            {
                // Sorgudaki tüm @ ile başlayan ifadelerin aşağıda karşılığı olmalı
                string sql = @"UPDATE teachers SET 
                       name_surname = @adsoyad, 
                       username = @uname, 
                       branch = @brans, 
                       birth_date = @dogum, 
                       phone_number = @tel,
                       email = @email 
                       WHERE teacher_id = @tid";

                MySqlCommand cmd = new MySqlCommand(sql, conn);

                // --- PARAMETRE TANIMLAMALARI ---
                cmd.Parameters.AddWithValue("@adsoyad", txtAdSoyad.Text);
                cmd.Parameters.AddWithValue("@uname", txtKullaniciAdi.Text);

                // HATA BURADAYDI: @brans parametresi tanımlandı. 
                // Görselde 'Branş' yazan yerdeki kutun textBox3 olduğu için oradan çekiyoruz.
                cmd.Parameters.AddWithValue("@brans", txtBrans.Text);

                cmd.Parameters.AddWithValue("@tel", txtTelefon.Text);
                cmd.Parameters.AddWithValue("@email", txtEmail.Text);
                cmd.Parameters.AddWithValue("@tid", hocaVerileri[3]);

                // Tarih Formatı Düzenleme (Incorrect date value hatasını önler)
                DateTime dt;
                if (DateTime.TryParse(txtDogumTarihi.Text, out dt))
                    cmd.Parameters.AddWithValue("@dogum", dt.ToString("yyyy-MM-dd"));
                else
                    cmd.Parameters.AddWithValue("@dogum", DBNull.Value);

                try
                {
                    conn.Open();
                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Bilgiler başarıyla güncellendi!");
                    textBoxHazirla(); // Kutuları tekrar kilitle
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Güncelleme hatası: " + ex.Message);
                }
            }
        }
    }
}