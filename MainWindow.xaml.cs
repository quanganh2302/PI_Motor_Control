using ACS.SPiiPlusNET;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace PI_Control
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private MotorViewModel VM => (MotorViewModel)DataContext;
        private const int AxisX = 1; // centralize mapping here or in VM
        private const int AxisY = 0;
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MotorViewModel
            {
                MotionAction = new MotionActions() // plug in your external file logic
            };
        }
        // X axis handlers
        private void BtnX_CCW_Down(object sender, MouseButtonEventArgs e)
        {
            (sender as UIElement)?.CaptureMouse();
            VM?.StartJog(AxisX, -VM.JogSpeed);
        }

        private void BtnX_CW_Down(object sender, MouseButtonEventArgs e)
        {
            (sender as UIElement)?.CaptureMouse();
            VM?.StartJog(AxisX, +VM.JogSpeed);
        }

        private void BtnX_MouseUp(object sender, RoutedEventArgs e)
        {
            VM?.StopJog(AxisX);
            (sender as UIElement)?.ReleaseMouseCapture();
        }

        private void BtnX_Stop_Click(object sender, RoutedEventArgs e)
        {
            VM?.StopJog(AxisX);
        }

        // Y axis handlers
        private void BtnY_CCW_Down(object sender, MouseButtonEventArgs e)
        {
            (sender as UIElement)?.CaptureMouse();
            VM?.StartJog(AxisY, -VM.JogSpeed);
        }

        private void BtnY_CW_Down(object sender, MouseButtonEventArgs e)
        {
            (sender as UIElement)?.CaptureMouse();
            VM?.StartJog(AxisY, +VM.JogSpeed);
        }

        private void BtnY_MouseUp(object sender, RoutedEventArgs e)
        {
            VM?.StopJog(AxisY);
            (sender as UIElement)?.ReleaseMouseCapture();
        }

        private void BtnY_Stop_Click(object sender, RoutedEventArgs e)
        {
            VM?.StopJog(AxisY);
        }
    }
}
