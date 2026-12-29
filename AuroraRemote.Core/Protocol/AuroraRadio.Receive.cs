namespace AuroraRemote.Core
{
    public sealed partial class AuroraRadio
    {
        private void Receive(byte[] data)
        {
            if (LogReceived && data.Length > 0)
            {
                DebugLogTextInsert("Radio", "Com1 RX: " + BitConverter.ToString(data, 0, data.Length).Replace("-", " "));
            }

            for (int i = 0; i < data.Length; i++)
            {
                if (Com.rxPrint >= Com.rxArray.Length - 1)
                {
                    Com.firstByte = Com.lastByte = false;
                    Com.rxPrint = -1;
                }
                if (Com.firstByte==false && data[i]== Com.startByte)
                {
                    if (Com.rxPrint == 36)
                    {
                        DebugLogTextInsert("Radio", "Channel: " + BitConverter.ToString(Com.rxArray, 24, 1).Replace("-", " "));
                    }
                    else if (Com.rxPrint == 11 )
                    {
                        DebugLogTextInsert("Radio", "Ref. code: " + BitConverter.ToString(Com.rxArray, 0, Com.rxPrint + 1).Replace("-", " "));
                    }
                    else if (Com.rxPrint >= 0 && Com.rxArray[1] != Convert.ToByte("0xde", 16))
                    {
                        DebugLogTextInsert("Radio", "New code: " + BitConverter.ToString(Com.rxArray, 0, Com.rxPrint + 1).Replace("-", " "));
                    }

                    if (DumpPackets && Com.rxPrint >= 0) // && data.Length > 0)
                    {
                        DebugLogTextInsert("Radio", "Dump: " + BitConverter.ToString(Com.rxArray, 0, Com.rxPrint + 1).Replace("-", " "));
                    }

                    Com.firstByte = true;
                    Com.rxPrint = -1;
                    Com.rxLength = 9;
                    Array.Clear(Com.rxArray, 0, Com.rxArray.Length);
                }

                if (Com.firstByte)
                {
                    Com.rxPrint += 1;
                    Com.rxArray[Com.rxPrint] = data[i];
                    Com.rxLength = Com.GetBytesLength(Com.rxArray, Com.rxPrint);
                }
                else
                {
                    Com.rxPrint += 1;
                    Com.rxArray[Com.rxPrint] = data[i];
                    Com.rxLength = Com.GetBytesLength(Com.rxArray, Com.rxPrint);
                }

                if (Com.firstByte && Com.rxLength <= Com.rxPrint)
                {
                    Com.lastByte = true;
                }

                if (Com.firstByte && Com.lastByte)
                {
                   // if (Com.rxPrint >= 0 && Com.rxArray[2] != Com.rxPrint-2 && Com.rxArray[1] != Convert.ToByte("0xe7", 16))
                   // {
                   //     DebugLogTextInsert("Radio", "ER2: " + BitConverter.ToString(Com.rxArray, 0, Com.rxPrint + 1).Replace("-", " "));
                   // }

                    if (DumpPackets && Com.rxPrint >= 0) // && data.Length > 0)
                    {
                        //DebugLogTextInsert("Radio", "Dump: " + BitConverter.ToString(Com.rxArray, 0, Com.rxLength + 1).Replace("-", " "));
                        DebugLogTextInsert("Radio", "Dump: " + BitConverter.ToString(Com.rxArray, 0, Com.rxPrint + 1).Replace("-", " "));
                    }
                    Com.firstByte = false;
                    Com.lastByte = false;
                    Com.rxPrint = -1;
  //                  Com.rxLength = 9;
                    if (Com.rxLength >= 0)
                    {
                        if (Com.rxArray[1] == Com.controlByte)
                        {
                            Com.controlStatus = true;
                            Com.statusByte = Com.rxArray[2];

                            byte[] displayBackLight = new byte[] { 0x21, 0x02, 0x83, 0x83 };
                            displayBackLight[3] = Com.rxArray[2];
                       //     KeySend("new", displayBackLight);

                        }
                        else
                        {
                            //                            Com.SetByte(Com.rxArray, Com.rxPrint);
                            DisplayChanged?.Invoke(DisplayUpdate.Decode(Com.rxArray));
                        }
                    }
                    Array.Clear(Com.rxArray, 0, Com.rxArray.Length);
                    RadioStatus(true);
                }


                //NEW
                /*
                                int clear = 0;

                                if (data[i].ToString("x2").Equals("ff")
                                        && SerialPort_value.data_receiving1.Length > 3
                                        && SerialPort_value.data_receiving1[0] == 255
                                        && SerialPort_value.data_receiving1[2] >= 17
                                        )
                                {
                                    SerialPort_value.status_receiving1 = 0;
                                    DebugLogTextInsert("Miss: ", BitConverter.ToString(SerialPort_value.data_receiving1, 0, SerialPort_value.data_receiving1.Length).Replace("-", " "));
                                    Array.Clear(SerialPort_value.data_receiving1, 0, SerialPort_value.data_receiving1.Length);
                                    Array.Resize(ref SerialPort_value.data_receiving1, 0);
                                    Array.Clear(SerialPort_value.data_receiving1int, 0, SerialPort_value.data_receiving1int.Length);
                                    Array.Resize(ref SerialPort_value.data_receiving1int, 0);
                                }

                                Array.Resize(ref SerialPort_value.data_receiving1, SerialPort_value.data_receiving1.Length + 1);
                                SerialPort_value.data_receiving1[SerialPort_value.data_receiving1.Length - 1] = data[i];
                                Array.Resize(ref SerialPort_value.data_receiving1int, SerialPort_value.data_receiving1int.Length + 1);
                                SerialPort_value.data_receiving1int[SerialPort_value.data_receiving1int.Length - 1] = data[i];

                                if (SerialPort_value.data_receiving1int[0] != 255
                                    && SerialPort_value.data_receiving1int.Length >= 2)
                                {
                                    SerialPort_value.status_receiving1 = 0;

                                    //if (checkBox_Ack.Checked)
                                    //{
                                    //    DebugLogTextInsert("WD: ", BitConverter.ToString(SerialPort_value.data_receiving1, 0, SerialPort_value.data_receiving1.Length).Replace("-", " "));
                                    //}

                                    clear++;
                                }

                                if (SerialPort_value.data_receiving1int[0].ToString("x2").Equals("ff"))
                                {
                                    if (SerialPort_value.data_receiving1int.Length >= 3 && SerialPort_value.data_receiving1.Length == SerialPort_value.data_receiving1int[2] + 3)
                                    {
                                        SerialPort_value.status_receiving1 = 0;
                                       // UpdateDisplay2(SerialPort_value.data_receiving1int);

                                        //if (checkBox_Print.Checked)
                                        //{
                                        //    DebugLogTextInsert("Print: ", BitConverter.ToString(SerialPort_value.data_receiving1, 0, SerialPort_value.data_receiving1.Length).Replace("-", " "));
                                        //}

                                        clear++;
                                    }

                                    if (SerialPort_value.data_receiving1int.Length >= 3
                                        && SerialPort_value.data_receiving1int[1].ToString("x2").Equals("e7")
                                        )
                                    {
                                        byte[] displayBackLight = new byte[] { 0x21, 0x02, 0x83, 0x83 };
                                        displayBackLight[3] = SerialPort_value.data_receiving1[2];
                                        //SerialPort1.Write(displayBackLight, 0, displayBackLight.Length);
                                        KeySend("SerialPortBackgroundWorkerData1_ProgressChanged", displayBackLight);

                                        if (SerialPort_value.data_receiving1int[2].ToString("x2").Equals("ef"))
                                        {
                                            // Light up redlamp
                                            RadioStatus(true, true);
                                        }
                                        else
                                        {
                                            // BackLight level
                                            RadioStatus(true);
                                        }

                                        SerialPort_value.status_receiving1 = 0;

                                        //if (checkBox_Light.Checked)
                                        //{
                                        //    DebugLogTextInsert("displayBackLight: ", BitConverter.ToString(SerialPort_value.data_receiving1, 0, SerialPort_value.data_receiving1.Length).Replace("-", " "));
                                        //}

                                        clear++;
                                    }
                                }

                                if (clear >= 1)
                                {
                                    Array.Clear(SerialPort_value.data_receiving1, 0, SerialPort_value.data_receiving1.Length);
                                    Array.Resize(ref SerialPort_value.data_receiving1, 0);
                                    Array.Clear(SerialPort_value.data_receiving1int, 0, SerialPort_value.data_receiving1int.Length);
                                    Array.Resize(ref SerialPort_value.data_receiving1int, 0);
                                }
                */
            }
        }

    }
}
