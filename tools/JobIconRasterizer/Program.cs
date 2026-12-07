using System.Drawing;using System.Drawing.Drawing2D;using System.Drawing.Imaging;using System.Globalization;using System.Text.RegularExpressions;using System.Xml.Linq;
var directory=Path.GetFullPath(args.FirstOrDefault()??"assets/job-icons");
foreach(var file in Directory.GetFiles(directory,"class_job_*.svg")){
 using var shape=new GraphicsPath(FillMode.Winding);var current=PointF.Empty;var start=PointF.Empty;PointF? control=null;
 foreach(var element in XDocument.Load(file).Descendants().Where(e=>e.Name.LocalName=="path")){
  var tokens=Regex.Matches(element.Attribute("d")!.Value,@"[A-Za-z]|[-+]?(?:[0-9]*\.)?[0-9]+(?:[eE][-+]?[0-9]+)?").Select(m=>m.Value).ToArray();int i=0;char command=' ';
  float Number()=>float.Parse(tokens[i++],CultureInfo.InvariantCulture);
  PointF Point(bool relative){var value=new PointF(Number(),Number());return relative?new(value.X+current.X,value.Y+current.Y):value;}
  void Line(PointF end){shape.AddLine(current,end);current=end;control=null;}
  void Quadratic(PointF cp,PointF end){shape.AddBezier(current,new(current.X+(cp.X-current.X)*2/3,current.Y+(cp.Y-current.Y)*2/3),new(end.X+(cp.X-end.X)*2/3,end.Y+(cp.Y-end.Y)*2/3),end);current=end;control=cp;}
  while(i<tokens.Length){
   if(char.IsLetter(tokens[i][0]))command=tokens[i++][0];bool relative=char.IsLower(command);
   switch(char.ToUpperInvariant(command)){
    case 'M':current=Point(relative);start=current;shape.StartFigure();control=null;command=relative?'l':'L';break;
    case 'L':Line(Point(relative));break;
    case 'H':Line(new(Number()+(relative?current.X:0),current.Y));break;
    case 'V':Line(new(current.X,Number()+(relative?current.Y:0)));break;
    case 'Q':var cp=Point(relative);var end=Point(relative);Quadratic(cp,end);break;
    case 'T':var reflect=control is {} previous?new PointF(2*current.X-previous.X,2*current.Y-previous.Y):current;Quadratic(reflect,Point(relative));break;
    case 'Z':shape.CloseFigure();current=start;control=null;command=' ';break;
    default:throw new InvalidDataException($"Unsupported SVG command {command} in {file}");
   }
  }
 }
 using var bitmap=new Bitmap(128,128,PixelFormat.Format32bppArgb);using var graphics=Graphics.FromImage(bitmap);
 graphics.SmoothingMode=SmoothingMode.AntiAlias;graphics.PixelOffsetMode=PixelOffsetMode.HighQuality;
 var bounds=shape.GetBounds();float scale=112/Math.Max(bounds.Width,bounds.Height);
 graphics.TranslateTransform((128-bounds.Width*scale)/2,(128-bounds.Height*scale)/2);graphics.ScaleTransform(scale,scale);graphics.TranslateTransform(-bounds.X,-bounds.Y);graphics.FillPath(Brushes.White,shape);
 var name="job-"+Path.GetFileNameWithoutExtension(file).Split('_').Last()+".png";bitmap.Save(Path.Combine(directory,name),ImageFormat.Png);
}
Console.WriteLine("Rasterized SVG job glyphs to transparent white 128px textures.");