using System;
using System.Windows;

namespace ConnectorInspection
{
    public class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            var app = new WPF.App();
            app.InitializeComponent();
            app.Run();
        }
    }
}