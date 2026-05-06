using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace odev
{
    public partial class teacher_edit : Form
    {
        public teacher_edit()
        {
            InitializeComponent();
        }

        private void teacher_edit_Load(object sender, EventArgs e)
        {
            ListViewHazirla();
            OgretmenleriListele();
        }

        private void ListViewHazirla()
        {
            listView1.View = View.Details;
            listView1.FullRowSelect = true;
            listView1.GridLines = true;
            listView1.Columns.Clear();
            listView1.Columns.Add("ID", 50);
            listView1.Columns.Add("İsim Soyisim", 140);
            listView1.Columns.Add("Kullanıcı Adı", 90);
            listView1.Columns.Add("Branş", 90);
            listView1.Columns.Add("Tel", 90);
            listView1.Columns.Add("E-mail", 110);
            listView1.Columns.Add("Doğum Tarihi", 90);
            // Şifreyi güvenlik nedeniyle listeye eklemiyoruz ama istersen ekleyebilirsin
        }

        private void OgretmenleriListele()
        {
            listView1.Items.Clear();
            using (var conn = DbHelper.GetConnection())
            {
                // Parolayı da çekiyoruz ki güncelleme yaparken kutuya dolsun
                string sql = "SELECT * FROM teachers";
                MySqlCommand cmd = new MySqlCommand(sql, conn);
                try
                {
                    conn.Open();
                    MySqlDataReader dr = cmd.ExecuteReader();
                    while (dr.Read())
                    {
                        ListViewItem item = new ListViewItem(dr["teacher_id"].ToString());
                        item.SubItems.Add(dr["name_surname"].ToString());
                        item.SubItems.Add(dr["username"].ToString());
                        item.SubItems.Add(dr["branch"].ToString());
                        item.SubItems.Add(dr["phone_number"].ToString());
                        item.SubItems.Add(dr["email"].ToString());

                        string tarih = dr["birth_date"] != DBNull.Value ?
                                       Convert.ToDateTime(dr["birth_date"]).ToString("dd.MM.yyyy") : "";
                        item.SubItems.Add(tarih);

                        // Tag özelliğinde parolayı saklıyoruz (Görünmez veri)
                        item.Tag = dr["password"].ToString();

                        listView1.Items.Add(item);
                    }
                }
                catch (Exception ex) { MessageBox.Show("Listeleme Hatası: " + ex.Message); }
            }
        }

        private void listView1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count > 0)
            {
                ListViewItem item = listView1.SelectedItems[0];
                txtAdSoyad.Text = item.SubItems[1].Text;
                txtKullaniciAdi.Text = item.SubItems[2].Text;
                txtBrans.Text = item.SubItems[3].Text;
                txtTelefon.Text = item.SubItems[4].Text;
                txtEmail.Text = item.SubItems[5].Text;
                txtDogumTarihi.Text = item.SubItems[6].Text;

                // Parolayı gizli veriden (Tag) alıp kutuya yazıyoruz
                txtParola.Text = item.Tag.ToString();
            }
        }

        // YENİ ÖĞRETMEN EKLE
        private void yeniOgretmenEkle_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtParola.Text)) { MessageBox.Show("Lütfen bir parola belirleyin!"); return; }

            using (var conn = DbHelper.GetConnection())
            {
                string sql = @"INSERT INTO teachers (name_surname, username, password, branch, phone_number, email, birth_date) 
                               VALUES (@ad, @un, @pass, @br, @tel, @mail, @dt)";

                MySqlCommand cmd = new MySqlCommand(sql, conn);
                ParametreleriDoldur(cmd);

                try
                {
                    conn.Open();
                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Yeni öğretmen başarıyla sisteme eklendi.");
                    OgretmenleriListele();
                }
                catch (Exception ex) { MessageBox.Show("Ekleme Hatası: " + ex.Message); }
            }
        }

        // BİLGİLERİ GÜNCELLE (KAYDET BUTONU)
        private void bilgiGuncelleKaydet_Click(object sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count == 0) return;
            string id = listView1.SelectedItems[0].Text;

            using (var conn = DbHelper.GetConnection())
            {
                string sql = @"UPDATE teachers SET 
                               name_surname=@ad, username=@un, password=@pass, branch=@br, 
                               phone_number=@tel, email=@mail, birth_date=@dt 
                               WHERE teacher_id=@id";

                MySqlCommand cmd = new MySqlCommand(sql, conn);
                ParametreleriDoldur(cmd);
                cmd.Parameters.AddWithValue("@id", id);

                try
                {
                    conn.Open();
                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Öğretmen bilgileri güncellendi.");
                    OgretmenleriListele();
                }
                catch (Exception ex) { MessageBox.Show("Güncelleme Hatası: " + ex.Message); }
            }
        }

        // ÖĞRETMENİ SİL BUTONU
        private void OgretmeniSil_Click(object sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count == 0) return;
            string id = listView1.SelectedItems[0].Text;

            if (MessageBox.Show("Bu öğretmeni silmek istediğinize emin misiniz?", "Dikkat", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                using (var conn = DbHelper.GetConnection())
                {
                    string sql = "DELETE FROM teachers WHERE teacher_id=@id";
                    MySqlCommand cmd = new MySqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@id", id);
                    try
                    {
                        conn.Open();
                        cmd.ExecuteNonQuery();
                        OgretmenleriListele();
                    }
                    catch (Exception ex) { MessageBox.Show("Silme Hatası: " + ex.Message); }
                }
            }
        }

        // Kod tekrarını önlemek için ortak parametre metodu
        private void ParametreleriDoldur(MySqlCommand cmd)
        {
            cmd.Parameters.AddWithValue("@ad", txtAdSoyad.Text);
            cmd.Parameters.AddWithValue("@un", txtKullaniciAdi.Text);
            cmd.Parameters.AddWithValue("@pass", txtParola.Text); // Yeni eklenen parola alanı
            cmd.Parameters.AddWithValue("@br", txtBrans.Text);
            cmd.Parameters.AddWithValue("@tel", txtTelefon.Text);
            cmd.Parameters.AddWithValue("@mail", txtEmail.Text);

            DateTime dt;
            if (DateTime.TryParse(txtDogumTarihi.Text, out dt))
                cmd.Parameters.AddWithValue("@dt", dt.ToString("yyyy-MM-dd"));
            else
                cmd.Parameters.AddWithValue("@dt", DBNull.Value);
        }
    }
}