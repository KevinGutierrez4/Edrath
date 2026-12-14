using System;
using System.IO;
using System.Threading;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    // Test-only capture from Unity's actual listener DSP. No synthetic review mix.
    public sealed class VeldrathJourneyAudioProbe:MonoBehaviour
    {
        float[] samples;int count,rate,channels,limit;volatile bool armed;string file;
        public void Arm(string path)
        {
            if(armed&&file==path)return;Flush();rate=AudioSettings.outputSampleRate;limit=rate*30;samples=new float[limit*8];count=0;channels=0;file=path;armed=true;
        }
        void OnAudioFilterRead(float[] data,int channelCount)
        {
            var buffer=samples;if(!armed||buffer==null)return;if(channels==0)channels=channelCount;
            if(channels<1||channels>8||channelCount!=channels)return;
            int cursor=Volatile.Read(ref count),n=Math.Min(data.Length,limit*channels-cursor);
            if(n>0){Array.Copy(data,0,buffer,cursor,n);Volatile.Write(ref count,cursor+n);}
            if(cursor+n>=limit*channels)armed=false;
        }
        void Update(){if(!armed&&file!=null)Flush();}
        public void Flush()
        {
            armed=false;if(file==null||samples==null)return;int n=Volatile.Read(ref count);double square=0;float peak=0;
            if(n>0&&channels>0)
            {
                using(var w=new BinaryWriter(File.Create(file))){w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+n*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)channels);w.Write(rate);w.Write(rate*channels*2);w.Write((short)(channels*2));w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(n*2);for(int i=0;i<n;i++){float v=samples[i];square+=v*v;peak=Mathf.Max(peak,Mathf.Abs(v));w.Write((short)Mathf.RoundToInt(Mathf.Clamp(v,-1,1)*32767));}}
            }
            File.WriteAllText(file+".json","{\"instrument\":\"Unity OnAudioFilterRead on the production listener\",\"samples\":"+n+",\"channels\":"+channels+",\"rate\":"+rate+",\"rms\":"+Math.Sqrt(n>0?square/n:0).ToString("R",System.Globalization.CultureInfo.InvariantCulture)+",\"peak\":"+peak.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"}");file=null;samples=null;
        }
        void OnDisable()=>Flush();
    }
}
