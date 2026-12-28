using System;
using System.Text;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
class Smoke {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string type,string title);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Rect bounds);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int key);
 struct Rect {public int Left,Top,Right,Bottom;}
 static void Test(bool condition,string action){if(!condition)throw new Exception(action+" failed");File.AppendAllText("work/release.txt",action+" passed\r\n");}
 static IntPtr Locate(Process app,bool palette) {
    for(int i=0;i<100;i++){
       Thread.Sleep(45);
       if(app.HasExited)return IntPtr.Zero;
       var h=FindWindow(null,"阿砚随行 · 圆脸版");uint pid;Rect r;
       if(h!=IntPtr.Zero&&GetWindowThreadProcessId(h,out pid)!=0&&pid==app.Id&&IsWindowVisible(h)&&GetWindowRect(h,out r)&&r.Right-r.Left>64&&((GetWindowLong(h,-20)&0x8000000)==0)==palette)return h;
    }return IntPtr.Zero;
 }
 static int Main(){
   File.WriteAllText("work/release.txt","x64 release (isolated desktop)\r\n");
   var dir=Path.GetFullPath("work/smoke");Directory.CreateDirectory(dir);
   var file=Path.Combine(dir,"阿砚随行.exe");
   try {
     File.Copy("work/bin/阿砚随行.exe",file,true);
     var psi=new ProcessStartInfo(file){UseShellExecute=false,WorkingDirectory=dir,CreateNoWindow=true};
     using(var app=Process.Start(psi)){
       try {
         var h=Locate(app,false);
         Test(h!=IntPtr.Zero,"visible real layered window");
         using(var repeat=Process.Start(psi)){
            bool closed=repeat.WaitForExit(4500);
            if(!closed)repeat.Kill();
            Test(closed&&repeat.ExitCode==0&&!app.HasExited,"repeat launch returns");
         }
         Thread.Sleep(400);
         PostMessage(h,0x204,new IntPtr(2),new IntPtr(0x00500050));
         PostMessage(h,0x205,IntPtr.Zero,new IntPtr(0x00500050));
         var menu=Locate(app,true);Test(menu!=IntPtr.Zero,"right click popover");
         Rect r;GetWindowRect(menu,out r);
         IntPtr point=new IntPtr((((r.Bottom-r.Top)*423/470)<<16)|((r.Right-r.Left)*270/346));
         PostMessage(menu,0x201,(IntPtr)1,point);PostMessage(menu,0x202,IntPtr.Zero,point);
         Test(app.WaitForExit(5000)&&app.ExitCode==0,"exit from popover");
         Test(File.Exists(Path.Combine(dir,"随行设置.ini")),"settings saved");
       }finally{if(!app.HasExited)app.Kill();}
     }return 0;
   }catch(Exception ex){File.AppendAllText("work/release.txt",ex.ToString());return 1;}
 }
}