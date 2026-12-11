using System;
using System.Text;
using System.IO.Ports;
using System.Threading;

namespace DanicaAutomation
{
    /// <summary>
    /// enum of control valve
    /// </summary>
    public enum ControlValve 
    {
        /// <summary>
        /// valve 1: located between regulator and test unit
        /// </summary>
        Valve1 = 0, 
        /// <summary>
        /// valave 2: exhaust valve
        /// </summary>
        Valve2 = 1 
    }

    /// <summary>
    /// static class to manage communication with hardware
    /// </summary>
    public class HardwareDevice
    {
        //singleton object with lock
        private static volatile HardwareDevice instance;
        private static object syncRoot = new Object();

        //private double regulatorPressure;
        //class fields
        private SerialPort serialPort;
        private string hardwareResponse;
        private bool[] valveState;  //false=close, true=open
        private volatile bool isIntialized = false;

        //default parameters, will be reset through methods
        private int timeout = 2000; //2000 millisecond 
        private int sleepTime = 20; //20 millisecond
        private string responseEnding = "\r\n";
        private int tryLimit = 3;

        /// <summary>
        /// private constructor
        /// </summary>
        private HardwareDevice() { }

        /// <summary>
        /// property, only way to get the object of HardwareDevice
        /// </summary>
        public static HardwareDevice Instance
        {
            get
            {
                lock (syncRoot)
                {
                    if (instance == null)
                    {
                        instance = new HardwareDevice();
                    }
                }
                return instance;
            }
        }

        /// <summary>
        /// load hardware: 1) establish communication with hardware, 2) test get command 3) set valve to close postion, 4) set pressure regulator to 0 psig
        /// </summary>
        /// <param name="tmpPortName">port name</param>
        /// <param name="tmpBaudRate">baud rate</param>
        /// <returns>true if LoadHardware is successful, false if something unexpected happens</returns>
        public bool LoadHardware(string tmpPortName, int tmpBaudRate)
        {
            if (isIntialized) return true;

            try
            {
                serialPort = new SerialPort();
                serialPort.DataReceived += new SerialDataReceivedEventHandler(serialPort_DataReceived);

                SetComportParameters(tmpPortName, tmpBaudRate);
                serialPort.Open();

                //TODO: need to call pressure to make sure that hardware is initialized successfully
                isIntialized = true;

                //set valve to default states: false=close,  true=open
                valveState = new bool[2] { true, false };
                SetValveState(valveState);
                Thread.Sleep(300);

                //set pressure to 0 psig
                SetRegulatorPressure(0);
                Thread.Sleep(300);
            }
            catch (Exception)
            {
                throw;
                //System.Windows.Forms.MessageBox.Show("Exception from Hardware.LoadHardware(): " + ex.Message);
            }
            return true;
        }

        /// <summary>
        /// to handle the event of receiving data from hardware
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        void serialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            hardwareResponse += serialPort.ReadExisting();
        }

        /// <summary>
        /// set the parameters to connect comport
        /// </summary>
        /// <param name="tmpPortName">port name</param>
        /// <param name="tmpBaudRate">baud rate</param>
        private void SetComportParameters(string tmpPortName, int tmpBaudRate)
        {
            serialPort.PortName = tmpPortName;
            serialPort.BaudRate = tmpBaudRate;
            serialPort.DataBits = 8;
            serialPort.Parity = Parity.None;
            serialPort.StopBits = StopBits.One;
            serialPort.Encoding = Encoding.Default;
        }
        /// <summary>
        /// process generic command which can be one of the three commands:
        /// 1) get (get housing and tank pressure and temperature)
        /// 2) set v xxxx (set valve state: x can only be 0 or 1, must be length of 4)
        /// 3) set p xx.xx (set regulator pressure in psig, maximum pressure is 99.99 psig)
        /// </summary>
        /// <param name="tmpCommand">command to firmware</param>
        /// <returns>true if receiving feedback from harware before timeout, false if something is wrong</returns>
        private bool ProcessCommand(string tmpCommand)
        {
            hardwareResponse = "";
            responseEnding = "\r\n";
            bool tmpNotFoundEnding = true;
            byte[] tmpCommandByte = Encoding.UTF8.GetBytes(tmpCommand +'\r');
            int tmpStartTick = Environment.TickCount;
            serialPort.Write(tmpCommandByte, 0, tmpCommandByte.Length);

            try
            {
                while (tmpNotFoundEnding)
                {
                    if (hardwareResponse.EndsWith(responseEnding))
                        tmpNotFoundEnding = false;
                    if ((Environment.TickCount - tmpStartTick) > timeout)
                    {
                        return false;
                    }
                    System.Threading.Thread.Sleep(sleepTime);
                }
            }
            catch (Exception)
            {
                return false;
            }
            return true;
        }

        /// <summary>
        /// set valves' state (open or close) 
        /// </summary>
        /// <param name=" tmpValveState">the target valves' state (defined in Enumerator ValveOperation </param>
        /// <returns>true if receiving message OK from firmware, otherwise throw exception</returns>
        public bool SetValveState(bool[] tmpValveState)
        {
            if (tmpValveState.Length != 2)
            {
                throw new Exception("Invalid Valve State: " + tmpValveState.ToString());
            }

            try
            {
                if (isIntialized == false)
                {
                    throw new Exception("HardwareDevice.LoadHardware() should be callled first");
                }

                string tmpValve = "";
                for (int i = 0; i < tmpValveState.Length; i++)
                {
                    if (tmpValveState[i] == true)
                        tmpValve += "1";
                    else
                        tmpValve += "0";
                }
                //Int32 tmpOperation = Convert.ToInt32(tmpValveOperation);
                string tmpCommand = "set v " + tmpValve;

                for (int i = 0; i < tryLimit; i++)
                {
                    bool tmpResult = ProcessCommand(tmpCommand);
                    //remove "\r\n"
                    hardwareResponse = hardwareResponse.Replace("\r\n", "");
                    string[] substr = hardwareResponse.Split(',');
                    string outResult = substr[substr.Length - 1];
                    //change valveState if the firmware response is correct
                    if (tmpResult == true && "TRUE".Equals(outResult.ToUpper()))
                    {
                        for (int j = 0; j < tmpValveState.Length; j++)
                        {
                            valveState[j] = tmpValveState[j];
                        }
                        return true;
                    }
                    System.Threading.Thread.Sleep(500);
                }
            }
            catch (Exception)
            {
                throw;
            }
            //throw exception if the command is not successful
            throw new Exception("Unable to set valve state: " + tmpValveState.ToString());
        }
        /// <summary>
        /// command to open or close one valve, throw exception if command is not successful
        /// </summary>
        /// <param name="tmpValve">index of valve</param>
        /// <param name="tmpIsOpen">true=open; false=close</param>
        public void OpenCloseValve(ControlValve tmpValve, bool tmpIsOpen)
        {
            try
            {
                if (isIntialized == false)
                {
                    throw new Exception("HardwareCoDevice.LoadHardware() should be callled first");
                }

                bool[] tmpValveState = new bool[2];
                //copy the valve state to tmpValveState
                for (int i = 0; i < valveState.Length; i++)
                {
                    tmpValveState[i] = valveState[i];
                }

                //change one value in the tmpValveState and send tmpValveState to firmware 
                int tmpIndex = (int)tmpValve;
                if (tmpIndex < 2 && tmpValveState[tmpIndex] != tmpIsOpen)
                {
                    tmpValveState[tmpIndex] = tmpIsOpen;
                }
                SetValveState(tmpValveState);
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// set regulator pressure
        /// </summary>
        /// <param name="tmpRegulatorPressure">the target regulator pressure </param>
        /// <returns>true if receiving message ok from firmware, otherwise throw exception</returns>
        public bool SetRegulatorPressure(double tmpRegulatorPressure)
        {
            // regulatorPressure = tmpRegulatorPressure;
            // double tmpVoltage = 5.0 * regulatorPressure / 102.0; //change pressure to voltage
            string tmpCommand = "set p " + tmpRegulatorPressure;

            try
            {
                if (isIntialized == false)
                {
                    throw new Exception("HardwareDevice.LoadHardware() should be callled first");
                }

                for (int i = 0; i < tryLimit; i++)
                {
                    bool tmpResult = ProcessCommand(tmpCommand);
                    //remove "\r\n"
                    hardwareResponse = hardwareResponse.Replace("\r\n", "");
                    string[] substr = hardwareResponse.Split(',');
                    string outResult = substr[substr.Length - 1];

                    if (tmpResult == true && "TRUE".Equals(outResult.ToUpper()))
                    {
                        return true;
                    }
                    System.Threading.Thread.Sleep(500);
                }
            }
            catch (Exception)
            {
                throw;
            }
            //throw exception if setting regulator pressure is not successful
            throw new Exception("Unable to set regluator pressure: " + tmpRegulatorPressure + " psig");
        }
    }

}
