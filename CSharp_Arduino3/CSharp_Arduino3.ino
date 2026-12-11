
#include <Wire.h>
#include <SPI.h>

byte DACI2CAddress = 96;  //I2C address for DAC
byte DACCommand = 64;  //Comand send to I2C before sending data to DAC

String inputString = "";         // a string to hold incoming data
boolean stringComplete = false;  // whether the string is complete

int valveCount = 2;  //number of valve
int valvePin[2] = {4, 5}; //pin assignment for valves
boolean valveState[2]= {true, false}; //valve1=open, valve2=close (open=high, close=low)

void setup() {
    // initialize serial:
    Serial.begin(115200);
    
    //start I2C library
    Wire.begin();
    
    for (int i=0; i<valveCount; i++)
    {
        pinMode(valvePin[i], OUTPUT);
        
        //set valve state
        if (valveState[i]==true)
        {    
            digitalWrite(valvePin[i], HIGH);
        }
        else
        {    
            digitalWrite(valvePin[i], LOW);
        }
    }
  
    // reserve 50 bytes for the inputString:
    inputString.reserve(50);
    inputString="";
}

void loop() {
  
    //there are three comands from COM ports
    //1. set p xxx       set pressure regulator
    //2. set v xxx       set valve
    //3. get             get pressures from digital pressure sensor via SPI or I2C (note: this command is not implemented yet)
    if (stringComplete) {
          if (inputString.startsWith("set"))
          {
              //Serial.print("receive message set: " + inputString);
              //check the second parameter
              if (inputString.startsWith("p", 4)) //set pressure(pig) Pmax =102 psig, the input format should be "set p xxx.xx", where x is the number (0-9)
              {
                  String tmpDataString = inputString.substring(6);
                  float tmpPressure = tmpDataString.toFloat();
                  SetRegulatorPressure(tmpPressure);
              }
              else if (inputString.startsWith("v", 4)) //set valve, the input format should be "set v yyyy", where y is the number 0 or 1
              { 
                  //int tmpValveState = inputString.substring(6).toInt();
                  SetValveState(inputString.substring(6));
              }
              else 
              {
                  Serial.println("FALSE Invalid Input(must be set p xxx or set v xxx): "+ inputString);
              }
          }
          else if (inputString.startsWith("get")) //reserved for future devopment
          {
             //Serial.println("receive message get: " + inputString);
             Read_SPI_I2C();
          }
          else
          {
              Serial.println("FALSE Input (must start with get or set): " + inputString);
          }
      
          // clear the string:
          inputString = "";
          stringComplete = false;
    }
}

/*
  SerialEvent occurs whenever a new data comes in the
 hardware serial RX.  This routine is run between each
 time loop() runs, so using delay inside loop can delay
 response.  Multiple bytes of data may be available.
 */
void serialEvent() {
  
    while (Serial.available()) {
        // get the new byte:
        char inChar = (char)Serial.read();     
        // if the incoming character is a carrige return, set a flag
        // so the main loop can do something about it:
        if (inChar == '\r') 
        {
            stringComplete = true;
            break;
        } 
        else     // add it to the inputString
        {
            inputString += inChar;
        }
    }
}

void SetRegulatorPressure(float tmpPressure)
{
      float tmpVolt;
      int16_t tmpVoltBitValue;
      byte tmpMSB;
      byte tmpLSB;
      
      //set the dac pressure
      tmpVolt = 5.0 * tmpPressure/102.0;
            
      if (tmpVolt > 5)
          tmpVolt = 5;
        
      tmpVoltBitValue = (int16_t)(tmpVolt*4095/5.0);
     
      Serial.print("Input Voltage = ");
      Serial.println(tmpVolt);
      
      Serial.print("Input bit = ");
      Serial.println(tmpVoltBitValue);
      
      tmpMSB = (byte)(tmpVoltBitValue >> 4);
      tmpLSB = (byte)(tmpVoltBitValue & 255);
      //tmpLSB = tmpLSB | 16;
      //tmpLSB = tmpLSB | 16; //make sure the last 4 bits be 1
      
      Serial.print("MSBIT bit = ");
      Serial.print(tmpMSB);
      Serial.print("LSB bit = ");
      Serial.print(tmpLSB);
      
      Wire.beginTransmission(DACI2CAddress);
      Wire.write(DACCommand);
      Wire.write(tmpMSB);
      Wire.write(tmpLSB);
      Wire.endTransmission();  

      Serial.print(",");
      Serial.println("TRUE");    
}

//tmpState is the state of 2 valves [valve0, valve1], the string value is either 0 or 1
void SetValveState(String tmpState)
{   
    char tmpValve[3];
    tmpState.toCharArray(tmpValve, 3); //convert first 4 letters of tmpState to char array

    Serial.print(tmpValve[3]);
    boolean tmpBool;
    for (int i=0; i<valveCount; i++)
    {
       //convert 1 to true, 0 to false
        if (tmpValve[i] == '1')  
        {
            tmpBool = true;
        }
        else
        {
            tmpBool = false;
        }
        
        //check to see valve state is changed
        if (valveState[i] != tmpBool)
        {
            if (tmpBool)
            {
                 digitalWrite(valvePin[i], HIGH);         
            }
            else
            {
                digitalWrite(valvePin[i], LOW);
            }
            valveState[i] = tmpBool; //reset the specific valve state
        }
    }
    Serial.print(",");
    Serial.println("TRUE");
}

//future maybe add smth about digital pressure sensors and data stuff
void Read_SPI_I2C()
{   
}