using MySqlConnector;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.ListViewItem;

namespace odev
{
    public partial class student_main : Form
    {// Login formundan gelen verileri tutacak dizi
        private string[] ogrenciVerileri;

        // Yapıcı metot (Constructor) - Form açılırken veriyi alır
        public student_main(string[] gelenDizi)
        {
            InitializeComponent();
            this.ogrenciVerileri = gelenDizi;
        }

        private ToolTip dersDetayToolTip = new ToolTip();
        private ListViewItem sonGezilenItem = null;
        private int sonGezilenSubItemIndex = -1;

        private void student_main_Load(object sender, EventArgs e)
        {
            // 1. ListView Görünüm Ayarlarını Yap
            SetupListView();

            // 2. Profil Bilgilerini Labellara Yaz
            if (ogrenciVerileri != null && ogrenciVerileri.Length >= 6)
            {
                label1.Text = ogrenciVerileri[0]; // Name - Surname
                label2.Text = ogrenciVerileri[1]; // Username
                label3.Text = ogrenciVerileri[2]; // Class Name (classes tablosundan)
                label4.Text = ogrenciVerileri[3]; // Birth Date
                label5.Text = ogrenciVerileri[4]; // Parent Phone

                // 3. Ders Programını Yükle (class_id index 5'te)
                string classId = ogrenciVerileri[5];
                LoadSchedule(classId);
            }
            else
            {
                MessageBox.Show("Öğrenci verileri eksik veya hatalı!");
            }
        }

        private void SetupListView()
        {
            listView1.View = View.Details;
            listView1.GridLines = true;
            listView1.FullRowSelect = true;

            // Sütunları oluştur
            listView1.Columns.Clear();
            listView1.Columns.Add("Saat", 80);
            listView1.Columns.Add("Pazartesi", 120);
            listView1.Columns.Add("Salı", 120);
            listView1.Columns.Add("Çarşamba", 120);
            listView1.Columns.Add("Perşembe", 120);
            listView1.Columns.Add("Cuma", 120);
        }

        private void LoadSchedule(string classId)
        {
            // DbHelper sınıfını kullandığını varsayıyorum
            using (var conn = DbHelper.GetConnection())
            {
                // Şemaya göre: schedule, lessons ve classes tablolarını birleştiriyoruz
                string sql = @"SELECT l.lesson_name, sch.day_of_week, sch.start_time 
                               FROM schedules sch
                               INNER JOIN lessons l ON sch.lesson_id = l.lesson_id
                               WHERE sch.class_id = @cid
                               ORDER BY sch.start_time ASC";

                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@cid", classId);

                try
                {
                    conn.Open();
                    MySqlDataReader reader = cmd.ExecuteReader();
                    listView1.Items.Clear();

                    while (reader.Read())
                    {
                        string dersAdi = reader["lesson_name"].ToString();
                        int gunNo = Convert.ToInt32(reader["day_of_week"]);
                        // start_time bir TimeSpan veya DateTime ise string'e çeviriyoruz
                        string saat = reader["start_time"].ToString();

                        // Aynı saatteki satırı bul veya yeni oluştur
                        ListViewItem satir = FindOrCreateTimeRow(saat);

                        // Gün numarasına göre (1=Pzt, 2=Salı...) ilgili sütuna yaz
                        if (gunNo >= 1 && gunNo <= 5)
                        {
                            satir.SubItems[gunNo].Text = dersAdi;
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ders Programı Hatası: " + ex.Message);
                }
            }
        }

        // Aynı başlangıç saatine sahip dersleri aynı satırda toplar
        private ListViewItem FindOrCreateTimeRow(string saat)
        {
            foreach (ListViewItem item in listView1.Items)
            {
                if (item.Text == saat) return item;
            }

            // Eğer o saat için satır yoksa yeni oluştur
            ListViewItem yeniSatir = new ListViewItem(saat);
            for (int i = 0; i < 5; i++) // 5 gün için boş subitem ekle
            {
                yeniSatir.SubItems.Add("");
            }
            listView1.Items.Add(yeniSatir);
            return yeniSatir;
        }
        private void listView1_MouseMove(object sender, MouseEventArgs e)
        {
            // Mouse'un tam olarak hangi satır ve sütunda (SubItem) olduğunu buluyoruz
            ListViewHitTestInfo info = listView1.HitTest(e.X, e.Y);

            // Eğer bir satır (Item) ve bir hücre (SubItem) üzerindeyse
            if (info.Item != null && info.SubItem != null)
            {
                int subItemIndex = info.Item.SubItems.IndexOf(info.SubItem);

                // ÖNEMLİ: subItemIndex == 0 ise "Saat" sütunundadır, ders yoktur. 
                // Dersler 1. sütundan (Pazartesi) başlar.
                if (subItemIndex > 0 && !string.IsNullOrEmpty(info.SubItem.Text))
                {
                    // Eğer hala aynı hücredeysek sürekli veritabanına sorgu atmasın
                    if (info.Item == sonGezilenItem && subItemIndex == sonGezilenSubItemIndex)
                        return;

                    string dersAdi = info.SubItem.Text;
                    string gunNo = subItemIndex.ToString(); // 1=Pzt, 2=Salı... (Sütun sırasıyla aynı)
                    string saat = info.Item.Text; // Satırın başındaki saat (09:00 gibi)
                    string classId = ogrenciVerileri[5];

                    // Öğretmen adını getir
                    string hoca = GetTeacherName(dersAdi, gunNo, saat, classId);

                    // ToolTip'i göster
                    dersDetayToolTip.Show($"Ders: {dersAdi}\nÖğretmen: {hoca}", listView1, e.X + 15, e.Y + 15, 2000);

                    // Şu anki hücreyi kaydet
                    sonGezilenItem = info.Item;
                    sonGezilenSubItemIndex = subItemIndex;
                }
                else
                {
                    // Boş hücreye geldiyse ToolTip'i gizle
                    dersDetayToolTip.Hide(listView1);
                    sonGezilenItem = null;
                    sonGezilenSubItemIndex = -1;
                }
            }
        }
        private string GetTeacherName(string dersAdi, string gun, string saat, string classId)
        {
            using (var conn = DbHelper.GetConnection())
            {
                // Şemana göre: schedules -> teachers bağlantısı
                string sql = @"SELECT t.name, t.surname 
                       FROM schedules sch
                       INNER JOIN teachers t ON sch.teacher_id = t.teacher_id
                       INNER JOIN lessons l ON sch.lesson_id = l.lesson_id
                       WHERE sch.class_id = @cid 
                       AND sch.day_of_week = @gun 
                       AND sch.start_time LIKE @saat
                       AND l.lesson_name = @ders";

                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@cid", classId);
                cmd.Parameters.AddWithValue("@gun", gun);
                cmd.Parameters.AddWithValue("@saat", saat + "%"); // 09:00 gelirse 09:00:00 ile eşleşsin diye %
                cmd.Parameters.AddWithValue("@ders", dersAdi);

                try
                {
                    conn.Open();
                    object result = cmd.ExecuteScalar();
                    if (result != null)
                    {
                        // Öğretmenin adını ve soyadını döndür
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                                return reader["name"].ToString() + " " + reader["surname"].ToString();
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Hata loglanabilir veya boş dönülebilir
                    MessageBox.Show("Bir hata oluştu: " + ex.Message);
                }
                return "Bilgi Bulunamadı";
            }
        }

        // Form kapandığında uygulamayı tamamen kapat (isteğe bağlı)
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            Application.Exit();
        }
    }
}
