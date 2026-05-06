using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace odev

{

    public class DbHelper

    {

        private static string connString = "Server=127.0.0.1;Port=3307;Database=odev_db;Uid=root;Pwd=1234;SslMode=None;";


        public static MySqlConnection GetConnection()

        {
            return new MySqlConnection(connString);
        }

    }

}