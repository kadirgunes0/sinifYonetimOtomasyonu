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

namespace odev
{
    public partial class student_edit : Form
    {
        Dictionary<string, int> siniflar = new Dictionary<string, int>();

        public student_edit()
        {
            InitializeComponent();
            ListViewHazirla();
        }

        private void student_edit_Load(object sender, EventArgs e)
        {
            SiniflariGetir(); // ComboBox'ı doldur
            Listele();        // Öğrencileri listele
            TextBoxlariAktifTut();
        }

        private void SiniflariGetir()
        {
            cmbSinif.Items.Clear();
            siniflar.Clear();
            using (var conn = DbHelper.GetConnection())
            {
                string sql = "SELECT class_id, class_name FROM classes";
                MySqlCommand cmd = new MySqlCommand(sql, conn);
                try
                {
                    conn.Open();
                    MySqlDataReader dr = cmd.ExecuteReader();
                    while (dr.Read())
                    {
                        string ad = dr["class_name"].ToString();
                        int id = Convert.ToInt32(dr["class_id"]);

                        cmbSinif.Items.Add(ad); // Görünecek isim
                        siniflar.Add(ad, id);   // Arka plandaki ID'yi sakla
                    }
                }
                catch (Exception ex) { MessageBox.Show("Sınıflar yüklenemedi: " + ex.Message); }
            }
        }

        private void Listele()
        {
            listView1.Items.Clear();
            using (var conn = DbHelper.GetConnection())
            {
                string sql = @"SELECT s.student_id, s.name, s.surname, c.class_name, s.username, s.parent_phone, s.birth_date 
                               FROM students s 
                               LEFT JOIN classes c ON s.class_id = c.class_id";
                MySqlCommand cmd = new MySqlCommand(sql, conn);
                try
                {
                    conn.Open();
                    MySqlDataReader dr = cmd.ExecuteReader();
                    while (dr.Read())
                    {
                        ListViewItem item = new ListViewItem(dr["student_id"].ToString());
                        item.SubItems.Add(dr["name"].ToString());
                        item.SubItems.Add(dr["surname"].ToString());
                        item.SubItems.Add(dr["class_name"] != DBNull.Value ? dr["class_name"].ToString() : "Sınıfsız");
                        item.SubItems.Add(dr["username"].ToString());
                        item.SubItems.Add(dr["parent_phone"].ToString());
                        item.SubItems.Add(dr["birth_date"] != DBNull.Value ? Convert.ToDateTime(dr["birth_date"]).ToString("yyyy-MM-dd") : "");
                        listView1.Items.Add(item);
                    }
                }
                catch (Exception ex) { MessageBox.Show("Listeleme Hatası: " + ex.Message); }
            }
        }

        private void btnKaydet_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtAd.Text) || cmbSinif.SelectedIndex == -1)
            {
                MessageBox.Show("Lütfen Ad ve Sınıf seçimi yapın!");
                return;
            }

            using (var conn = DbHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    string sql;
                    if (string.IsNullOrEmpty(txtNo.Text))
                    {
                        sql = @"INSERT INTO students (name, surname, class_id, username, password, parent_phone, birth_date) 
                                VALUES (@ad, @soyad, @cid, @uname, @pass, @tel, @bdate)";
                    }
                    else
                    {
                        sql = @"UPDATE students SET name=@ad, surname=@soyad, class_id=@cid, 
                                username=@uname, password=@pass, parent_phone=@tel, birth_date=@bdate 
                                WHERE student_id=@sid";
                    }

                    MySqlCommand cmd = new MySqlCommand(sql, conn);
                    if (!string.IsNullOrEmpty(txtNo.Text)) cmd.Parameters.AddWithValue("@sid", txtNo.Text);

                    cmd.Parameters.AddWithValue("@ad", txtAd.Text);
                    cmd.Parameters.AddWithValue("@soyad", txtSoyad.Text);

                    // COMBOBOX'TAN ID ÇEKME:
                    string secilenSinif = cmbSinif.SelectedItem.ToString();
                    cmd.Parameters.AddWithValue("@cid", siniflar[secilenSinif]);

                    cmd.Parameters.AddWithValue("@uname", txtKullaniciAdi.Text);
                    cmd.Parameters.AddWithValue("@pass", txtParola.Text);
                    cmd.Parameters.AddWithValue("@tel", txtVeliTel.Text);
                    cmd.Parameters.AddWithValue("@bdate", string.IsNullOrWhiteSpace(txtDogumTarihi.Text) ? (object)DBNull.Value : txtDogumTarihi.Text);

                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Kayıt veritabanına başarıyla işlendi!");
                    Listele();
                    AlanlariTemizle();
                }
                catch (Exception ex) { MessageBox.Show("Kayıt Hatası: " + ex.Message); }
            }
        }

        private void listView1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count > 0)
            {
                btnSil.Enabled = true;
                ListViewItem item = listView1.SelectedItems[0];
                txtNo.Text = item.Text;
                txtAd.Text = item.SubItems[1].Text;
                txtSoyad.Text = item.SubItems[2].Text;

                // ComboBox'ta ilgili sınıfı seçili yap
                string sinifAdi = item.SubItems[3].Text;
                if (cmbSinif.Items.Contains(sinifAdi))
                    cmbSinif.SelectedItem = sinifAdi;
                else
                    cmbSinif.SelectedIndex = -1;

                txtKullaniciAdi.Text = item.SubItems[4].Text;
                txtVeliTel.Text = item.SubItems[5].Text;
                txtDogumTarihi.Text = item.SubItems[6].Text;
            }
        }

        private void btnSil_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtNo.Text)) return;
            if (MessageBox.Show("Silinsin mi?", "Onay", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                using (var conn = DbHelper.GetConnection())
                {
                    string sql = "DELETE FROM students WHERE student_id=@id";
                    MySqlCommand cmd = new MySqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@id", txtNo.Text);
                    try { conn.Open(); cmd.ExecuteNonQuery(); Listele(); AlanlariTemizle(); } catch (Exception ex) { MessageBox.Show(ex.Message); }
                }
            }
        }

        private void AlanlariTemizle()
        {
            foreach (Control c in this.Controls) if (c is TextBox) c.Text = "";
            cmbSinif.SelectedIndex = -1;
            txtNo.Clear();
            btnSil.Enabled = false;
        }

        private void TextBoxlariAktifTut()
        {
            txtNo.ReadOnly = true;
            txtAd.ReadOnly = false;
            txtSoyad.ReadOnly = false;
            txtKullaniciAdi.ReadOnly = false;
            txtParola.ReadOnly = false;
            txtVeliTel.ReadOnly = false;
            txtDogumTarihi.ReadOnly = false;
        }

        private void ListViewHazirla()
        {
            listView1.View = View.Details;
            listView1.FullRowSelect = true;
            listView1.GridLines = true;
            listView1.Columns.Clear();
            listView1.Columns.Add("ID", 50);
            listView1.Columns.Add("Ad", 100);
            listView1.Columns.Add("Soyad", 100);
            listView1.Columns.Add("Sınıf", 80);
            listView1.Columns.Add("Kullanıcı Adı", 100);
            listView1.Columns.Add("Veli Tel", 110);
            listView1.Columns.Add("Doğum Tarihi", 100);
        }

        private void btnDuzenle_Click(object sender, EventArgs e) { txtAd.Focus(); }
    }
}