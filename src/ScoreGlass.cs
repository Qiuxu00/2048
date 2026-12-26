using System;
using System.Drawing;

namespace Game2048
{
    public partial class Window
    {
        const int PanelLeft=560,PanelWidth=(W-PanelLeft)/4,PanelHeight=H/4;
        readonly int[] panelPixels=new int[PanelWidth*PanelHeight];
        readonly int[] temporary=new int[PanelWidth*PanelHeight];
        int[] panelOutput;
        Bitmap panel;

        // Average the scene's own RGB channels. No white wash or color tint.
        static void BlurPass(int[] input,int[] output,int lines,int count,int stride,int step)
        {
            const int radius=5,diameter=2*radius+1;
            for(int line=0;line<lines;line++)
            {
                int start=line*stride;
                int r=0,g=0,b=0;
                for(int k=-radius;k<=radius;k++)
                {
                    int v=input[start+Math.Max(0,k)*step];
                    r+=(v>>16)&255;g+=(v>>8)&255;b+=v&255;
                }
                for(int i=0;i<count;i++)
                {
                    output[start+i*step]=((r+radius)/diameter<<16)|((g+radius)/diameter<<8)|(b+radius)/diameter;
                    int a=input[start+Math.Max(0,i-radius)*step];
                    int z=input[start+Math.Min(count-1,i+radius+1)*step];
                    r+=((z>>16)&255)-((a>>16)&255);
                    g+=((z>>8)&255)-((a>>8)&255);
                    b+=(z&255)-(a&255);
                }
            }
        }
        void BlurPanel()
        {
            for(int y=0;y<PanelHeight;y++)
                Array.Copy(low,y*(W/4)+PanelLeft/4,panelPixels,y*PanelWidth,PanelWidth);
            for(int i=0;i<3;i++)
            {
                BlurPass(panelPixels,temporary,PanelHeight,PanelWidth,PanelWidth,1);
                BlurPass(temporary,panelPixels,PanelWidth,PanelHeight,1,PanelWidth);
            }
            for(int y=0;y<PanelHeight;y++)
            {
                float opacity=214*Smooth((y*4-108)/30f)*Smooth((618-y*4)/50f);
                for(int x=0;x<PanelWidth;x++)
                {
                    int i=y*PanelWidth+x, pixel=panelPixels[i];
                    int u=PanelLeft+x*4+2;
                    int a=(int)(opacity*Smooth((u-573)/69f)*Smooth((979-u)/57f));
                    panelPixels[i]=a<<24 | (((pixel>>16)&255)*a/255)<<16 |
                        (((pixel>>8)&255)*a/255)<<8 | (pixel&255)*a/255;
                }
            }
            Expand(panelPixels,PanelWidth,panelOutput,panel,0,0,PanelWidth,PanelHeight);
        }
    }
}
