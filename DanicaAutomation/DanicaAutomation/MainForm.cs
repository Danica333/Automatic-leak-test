using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Threading;

namespace DanicaAutomation
{

    public partial class MainForm : Form
    {

        private bool valve1Open, valve2Open;

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            HardwareDevice.Instance.SetRegulatorPressure(0);
            Thread.Sleep(500);
            bool[] defaultValveState = new bool[2] { true, true };
            HardwareDevice.Instance.SetValveState(defaultValveState);
        }

        private void txtBoxSetPressure_TextChanged(object sender, EventArgs e)
        {
            double tmpInput;
            if (double.TryParse(txtBoxSetPressure.Text, out tmpInput) == false)
            {
                MessageBox.Show("Incorrect Input");
            }
            /*
            int tmpLen = txtBoxSetPressure.Text.Length;
            char tmpChar = txtBoxSetPressure.Text[tmpLen - 1];
            //make sure the second input is correct
            if (tmpLen == 2)
            {

            }
            */
        }

        private void btnBackspace_Click(object sender, EventArgs e)
        {
            txtBoxSetPressure.Focus();
            SendKeys.Send("{BACKSPACE}");
        }

        private void btnNumber_Click(object sender, EventArgs e)
        {
            Button tmpBtn = (Button)sender;
            txtBoxSetPressure.Focus();
            SendKeys.Send(tmpBtn.Text);
        }

        private void btnGo_Click(object sender, EventArgs e)
        {
            double tmpSetPressure;
            bool tmpValidInput = double.TryParse(txtBoxSetPressure.Text, out tmpSetPressure);
            bool tmpSetPressureOK = false;

            if (tmpValidInput && tmpSetPressure <= 100)
            {
                if ((tmpSetPressureOK = HardwareDevice.Instance.SetRegulatorPressure(tmpSetPressure)) == false)
                {

                    MessageBox.Show("Unable to set regulator's pressure");
                    return;
                }
            }
        }

        private void btnValve_Click(object sender, EventArgs e)
        {
            Button tmpBtn = (Button)sender;

            if (tmpBtn.Name.Equals(btnValve1.Name))
            {
                if (valve1Open)
                {
                    btnValve1.Image = Properties.Resources.close;
                    //HardwareCommunicator.SetValveState(ValveState.Close1);
                    HardwareDevice.Instance.OpenCloseValve(ControlValve.Valve1, false);
                }
                else
                {
                    btnValve1.Image = Properties.Resources.open;
                    //HardwareCommunicator.SetValveState(ValveState.Open1);
                    HardwareDevice.Instance.OpenCloseValve(ControlValve.Valve1, true);
                }
                valve1Open = !valve1Open;
            }
            else if ((tmpBtn.Name.Equals(btnValve2.Name)))
            {
                if (valve2Open)
                {
                    btnValve2.Image = Properties.Resources.close;
                    //HardwareCommunicator.SetValveState(ValveState.Close2);
                    HardwareDevice.Instance.OpenCloseValve(ControlValve.Valve2, false);
                }
                else
                {
                    btnValve2.Image = Properties.Resources.open;
                    //HardwareCommunicator.SetValveState(ValveState.Open2);
                    HardwareDevice.Instance.OpenCloseValve(ControlValve.Valve2, true);
                }
                valve2Open = !valve2Open;
            }
        }

        public MainForm()
        {
            InitializeComponent();
            valve1Open = true;
            valve2Open = false;
            HardwareDevice.Instance.LoadHardware("COM11", 115200);
        }
    }
}
