using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.IO.Compression;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LeafReader {
 public static class SelfTests {
  static List<string> lines=new List<string>();
  static void Check(bool ok,string label){if(!ok)throw new Exception("FAIL: "+label);lines.Add("PASS: "+label);}
  static Book Dummy(int count){return new Book{Id="test",Title="test",Pages=Enumerable.Range(0,count).Select(i=>new Page{Path="page"+i,Width=600,Height=900}).ToList()};}
  static void Art(string path,int number,int width,int height,Color color){
   var v=new DrawingVisual();using(var d=v.RenderOpen()){
    d.DrawRectangle(new SolidColorBrush(color),null,new Rect(0,0,width,height));
    d.DrawEllipse(new SolidColorBrush(Color.FromArgb(45,255,255,255)),null,new Point(width*.8,height*.35),width*.7,width*.7);
    d.DrawRectangle(new SolidColorBrush(Color.FromArgb(40,0,0,0)),null,new Rect(width*.12,height*.55,width*.76,height*.32));
    var face=new Typeface("Microsoft YaHei UI");d.DrawText(new FormattedText("LEAF / DEMO",System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,face,Math.Max(16,width*.043),Brushes.White,1),new Point(width*.09,height*.08));
    d.DrawText(new FormattedText(number.ToString("00"),System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,face,width*.33,Brushes.White,1),new Point(width*.08,height*.22));
    d.DrawText(new FormattedText("阅读测试\n"+width+" × "+height,System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,face,width*.052,Brushes.White,1),new Point(width*.18,height*.64));
   }var bitmap=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);bitmap.Render(v);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var s=File.Create(path))png.Save(s);
  }
  static void Screenshot(Window window,string path){window.UpdateLayout();var content=(FrameworkElement)window.Content;var bitmap=new RenderTargetBitmap((int)content.ActualWidth,(int)content.ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(content);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var s=File.Create(path))png.Save(s);}
  static void Key(MainWindow window,System.Windows.Input.Key key){var source=PresentationSource.FromVisual(window);var e=new KeyEventArgs(Keyboard.PrimaryDevice,source,Environment.TickCount,key){RoutedEvent=Keyboard.PreviewKeyDownEvent};window.RaiseEvent(e);Check(e.Handled,"keyboard handled "+key);}
  public static async Task<int> Run(string directory){
   Directory.CreateDirectory(directory);Settings.StatePath=Path.Combine(directory,"settings.json");MainWindow window=null;
   try{
    var sorted=new[]{"10.png","02.png","1.png","2.png","page999999999999999.png","page10.png"}.OrderBy(x=>x,NaturalOrder.Instance).ToArray();Check(Array.IndexOf(sorted,"2.png")<Array.IndexOf(sorted,"10.png"),"natural numeric sort");Check(Array.IndexOf(sorted,"page10.png")<Array.IndexOf(sorted,"page999999999999999.png"),"long numeric names do not overflow");
    Book book=Dummy(20);Check(Paging.Count(book,0,1,true,true)==1,"cover stays single");Check(Paging.Count(book,1,1,true,true)==2,"two portrait pages form spread");Check(Paging.Next(book,10,1,true,true)==12,"11-12 advances to 13-14");
    int adjusted=10+1;Check(adjusted==11&&Paging.Count(book,adjusted,1,true,true)==2,"nudge 11-12 to 12-13");Check(Paging.Next(book,adjusted,1,true,true)==13,"adjusted spread advances to 14-15");Check(Paging.Previous(book,13,1,true,true)==11,"reverse preserves adjusted pair");
    Check(Paging.Next(book,18,1,true,true)==18,"last complete spread does not repeat its final page");Check(Paging.Previous(book,0,1,true,true)==0,"first boundary clamp");
    book.Pages[4].Width=1800;Check(Paging.Count(book,4,2,true,true)==1,"landscape image alone in RTL");Check(Paging.Count(book,3,1,true,true)==1,"portrait before wide image remains single");Check(Paging.Count(book,4,1,false,false)==2,"automatic landscape detection can be disabled");Check(Paging.Count(book,2,0,true,true)==1,"standard mode one image");
    Check(Paging.Previous(book,4,1,true,true)==3,"reverse from landscape returns isolated portrait, preserving pairing");
    bool walks=true;for(int length=1;length<=35;length++){var sample=Dummy(length);for(int i=4;i<length;i+=7)sample.Pages[i].Width=1800;
     for(int anchor=0;anchor<length;anchor++){var starts=new List<int>();var visited=new List<int>();int p=0;
      while(true){starts.Add(p);int n=Paging.Count(sample,p,1,true,true,anchor);for(int j=0;j<n;j++)visited.Add(p+j);int next=Paging.Next(sample,p,1,true,true,anchor);if(next==p)break;p=next;}
      walks &= visited.SequenceEqual(Enumerable.Range(0,length));for(int j=starts.Count-1;j>0;j--)walks &= Paging.Previous(sample,starts[j],1,true,true,anchor)==starts[j-1];
     }
    }Check(walks,"630 pairing walks cover each page once and reverse exactly, including manual anchors and landscape pages");
    string root=Path.Combine(directory,"library");string alpha=Path.Combine(root,"01 森林来信"),nested=Path.Combine(root,"系列","02 夜行列车");Directory.CreateDirectory(alpha);Directory.CreateDirectory(nested);Directory.CreateDirectory(Path.Combine(root,"empty"));
    for(int i=1;i<=16;i++)Art(Path.Combine(alpha,i+".png"),i,i==8?1200:600,900,Color.FromRgb((byte)(45+i*5),(byte)(96+i*3),(byte)(86+i*2)));
    for(int i=1;i<=5;i++)Art(Path.Combine(nested,i+".png"),i,600,i==3?2600:1000,Color.FromRgb(68,(byte)(68+i*10),(byte)(105+i*12)));
    string zipPath=Path.Combine(root,"03 雨后的城市.cbz");if(File.Exists(zipPath))File.Delete(zipPath);using(var zip=ZipFile.Open(zipPath,ZipArchiveMode.Create)){zip.CreateEntryFromFile(Path.Combine(alpha,"2.png"),"chapter/2.png");zip.CreateEntryFromFile(Path.Combine(alpha,"10.png"),"chapter/10.png");zip.CreateEntryFromFile(Path.Combine(alpha,"1.png"),"chapter/1.png");}
    Directory.SetCreationTimeUtc(alpha,new DateTime(2022,1,1,0,0,0,DateTimeKind.Utc));Directory.SetCreationTimeUtc(nested,new DateTime(2020,1,1,0,0,0,DateTimeKind.Utc));File.SetCreationTimeUtc(zipPath,new DateTime(2021,1,1,0,0,0,DateTimeKind.Utc));
    var scan=Library.Scan(new[]{root,alpha});Check(scan.Books.Count==3,"recursive scan, archives, overlapping roots deduplicated, empty folders ignored");var a=scan.Books.First(b=>b.Id==alpha);Check(a.Pages[0].Name=="1.png"&&a.Pages[9].Name=="10.png","cover and pages use natural filename order");
    Check(Library.ByCreated(scan.Books,true).Select(b=>b.Id).SequenceEqual(new[]{alpha,zipPath,nested}),"creation descending uses folder and archive filesystem timestamps");
    Check(Library.ByCreated(scan.Books,false).Select(b=>b.Id).SequenceEqual(new[]{nested,zipPath,alpha}),"creation ascending uses folder and archive filesystem timestamps");
    var ties=new[]{new Book{Id="b",Title="10",CreatedUtc=a.CreatedUtc},new Book{Id="a",Title="2",CreatedUtc=a.CreatedUtc}};Check(Library.ByCreated(ties,true).First().Title=="2","creation timestamp ties use stable natural name order");
    Check(a.SourceKey=="local:"+alpha.ToUpperInvariant(),"overlapping imports use most specific parent source");
    var groups=ShelfGroups.Groups(scan.Books);Check(groups.Count==2&&groups.Sum(g=>g.GroupCount)==3,"source grouping keeps all books once including CBZ");Check(groups.First(g=>g.GroupCount==2).Pages[0]==scan.Books.Where(b=>b.SourceKey==groups.First(g=>g.GroupCount==2).GroupId).OrderBy(b=>b.Title,NaturalOrder.Instance).First().Pages[0],"source folder cover uses first naturally sorted child");
    var other=new Book{Id="remote:one:book",Title="same",SourceKey="remote:one:root",SourceName="same",Pages=a.Pages};var remoteTwo=new Book{Id="remote:two:book",Title="same",SourceKey="remote:two:root",SourceName="same",Pages=a.Pages};Check(ShelfGroups.Groups(new[]{other,remoteTwo}).Count==2,"equal remote root names remain separate by server identity");
    var boundary=new Book{Id=alpha+"-other",Folder=alpha+"-other"};ShelfGroups.AssignLocal(boundary,new[]{alpha});Check(boundary.SourceKey!="local:"+alpha.ToUpperInvariant(),"source membership observes path separators");
    var archive=scan.Books.First(b=>b.Id==zipPath);archive.Pages[0].ReadInfo();Check(archive.Pages.Count==3&&archive.Pages[0].Name=="chapter/1.png"&&archive.Pages[0].Decode(300).PixelWidth==300,"CBZ natural order and direct decode");
    var missing=Library.Scan(new[]{Path.Combine(directory,"missing")});Check(missing.Books.Count==0&&missing.Warnings.Count==1,"missing source reported without crash");
    File.WriteAllText(Path.Combine(directory,"broken.png"),"invalid image");var broken=new Page{Path=Path.Combine(directory,"broken.png")};broken.ReadInfo();Check(broken.Error!=null,"corrupt image produces readable error");
    var original=BitmapFrame.Create(new Uri(Path.Combine(alpha,"1.png")));var formats=new Dictionary<string,BitmapEncoder>{{"jpg",new JpegBitmapEncoder()},{"gif",new GifBitmapEncoder()},{"bmp",new BmpBitmapEncoder()},{"tiff",new TiffBitmapEncoder()}};
    foreach(var format in formats){string file=Path.Combine(directory,"format."+format.Key);format.Value.Frames.Add(original);using(var stream=File.Create(file))format.Value.Save(stream);var p=new Page{Path=file};p.ReadInfo();Check(p.Error==null&&p.Decode(300).PixelWidth==300,format.Key+" format decode");}
    for(int o=2;o<=8;o++){var metadata=new BitmapMetadata("jpg");metadata.SetQuery("/app1/ifd/{ushort=274}",(ushort)o);var encoder=new JpegBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(original,null,metadata,null));string file=Path.Combine(directory,"orientation"+o+".jpg");using(var stream=File.Create(file))encoder.Save(stream);var p=new Page{Path=file};p.ReadInfo();Check(p.Width==(o>=5?900:600)&&p.Decode(300).PixelWidth==300,"EXIF orientation "+o+" dimensions and decode");}
    var settings=new Settings();settings.Roots.Add(root);settings.Books[alpha]=new Progress{Page=11,Mode=2,Fraction=.37,Bookmarks=new List<int>{3,11}};Check(settings.Save()==null,"atomic settings save");var restored=Settings.Load();Check(restored.Get(a).Page==11&&restored.Get(a).Mode==2&&restored.Get(a).Bookmarks.Contains(11),"progress, reading direction and bookmarks survive reload");restored.Get(a).Page=999;Check(restored.Get(a).Page==15,"deleted pages clamp saved progress");
    settings.Books.Clear();settings.ShelfSort=3;settings.Save();window=new MainWindow(true,new string[0]);window.WindowStartupLocation=WindowStartupLocation.Manual;window.Left=-20000;window.Top=-20000;window.Width=1220;window.Height=820;window.Show();window.SetTestBooks(scan.Books);Check(window.ShelfControl.VisibleGridButtons==2&&ShelfGrid.ShowsGridButton(a)&&!ShelfGrid.ShowsGridButton(archive),"multi-page local folders expose the grid button, archives do not");Check(window.SidebarVisible&&!window.SidebarOpen,"sidebar edge is available and starts collapsed");Check(window.SidebarRowCount>=3,"sidebar lists all books and sources");window.RevealSidebar();await Task.Delay(260);Check(window.SidebarOpen&&Math.Abs(window.SidebarOffset)<1,"sidebar slide-in animation settles at the edge");window.CollapseSidebar();Check(!window.SidebarOpen&&window.SidebarOffset<=-247,"sidebar collapses off-screen");window.Width=960;window.UpdateLayout();await Task.Delay(250);Check(!window.SidebarVisible,"sidebar edge hides under 1120px");window.Width=1220;window.UpdateLayout();await Task.Delay(250);Check(window.SidebarVisible&&!window.SidebarOpen,"sidebar edge returns above 1120px");Check(window.ShelfSortControl.SelectedIndex==3,"creation sorting preference restored on startup");window.ShelfSortControl.SelectedIndex=4;window.State.Save();Check(Settings.Load().ShelfSort==4,"changed shelf sort persists");window.ShelfSortControl.SelectedIndex=3;await Task.Delay(1000);Screenshot(window,Path.Combine(directory,"01-bookshelf.png"));var pageGrid=new PageGrid(a,i=>{});pageGrid.WindowStartupLocation=WindowStartupLocation.Manual;pageGrid.Left=-20000;pageGrid.Top=-20000;pageGrid.Show();await Task.Delay(1500);Screenshot(pageGrid,Path.Combine(directory,"14-page-grid.png"));pageGrid.Close();
    window.SetShelfGrouped(true);Check(window.ShelfControl.BookCount==2,"grouped view displays source folders");window.State.Save();Check(Settings.Load().ShelfGrouped,"bookshelf grouping preference survives save");var testTree=ShelfTree.Build(scan.Books);var treeRoot=testTree.First(n=>n.SourceKey=="local:"+root.ToUpperInvariant());var seriesNode=treeRoot.Children.First(n=>n.Name=="系列");window.SelectShelfNode(treeRoot.Key);Check(window.ShelfControl.BookCount==2&&window.ShelfUpControl.Visibility==Visibility.Visible,"source node shows folder cards and its direct book");await Task.Delay(300);Screenshot(window,Path.Combine(directory,"00-grouped-folder.png"));window.SelectShelfNode(seriesNode.Key);Check(window.ShelfControl.BookCount==1&&window.ShelfItems.All(b=>b.GroupId==null),"series node lists its leaf book directly");Check(window.ShelfBreadcrumb.Length==3&&window.ShelfCanGoUp,"breadcrumb and back state follow the folder path");await Task.Delay(300);Screenshot(window,Path.Combine(directory,"00-grouped-children.png"));await window.OpenBook(scan.Books.First(b=>b.Id==nested));Key(window,System.Windows.Input.Key.Escape);Check(window.ShelfControl.BookCount==1&&window.ShelfUpControl.Visibility==Visibility.Visible,"returning from reader preserves current folder");Key(window,System.Windows.Input.Key.Escape);Check(window.ShelfControl.BookCount==2&&window.ShelfUpControl.Visibility==Visibility.Visible,"escape returns to the source");Key(window,System.Windows.Input.Key.Escape);Check(window.ShelfControl.BookCount==2&&window.ShelfUpControl.Visibility==Visibility.Collapsed,"escape returns to all sources");window.SelectShelfNode("deleted-node");Check(window.ShelfKey==null,"unknown folder falls back to all books");window.SelectShelfNode(treeRoot.Key);window.ShelfSearch.Text="夜行";Check(window.ShelfControl.BookCount==1,"source-level search retains only matching books");window.ShelfSearch.Clear();var nestedBook=scan.Books.First(b=>b.Id==nested);window.State.Books[nestedBook.Id]=new Progress{LastRead="2026-10-18T12:00:00Z",Page=1};window.SetTestBooks(scan.Books);Check(window.ShelfContinueVisible&&window.ShelfContinueId==nestedBook.Id,"continue reading follows the latest read book in scope");await Task.Delay(500);window.SelectShelfNode(null);Screenshot(window,Path.Combine(directory,"00-grouped-sources.png"));window.SelectShelfNode(treeRoot.Key);window.SetShelfGrouped(false);Check(window.ShelfControl.BookCount==2,"flat view restores all books under the source");window.SetShelfGrouped(true);window.SelectShelfNode(null);
    await window.OpenBook(a);window.Reader.SetMode(1);window.Reader.Jump(10);window.Reader.Nudge(1);Check(window.Reader.Progress.Page==11&&window.Reader.VisibleCount==2,"live reader nudge shows 12-13");window.Reader.Turn(1);Check(window.Reader.Progress.Page==13,"live reader next shows 14-15");window.Reader.Turn(-1);Check(window.Reader.Progress.Page==11,"live reader previous returns 12-13");await Task.Delay(600);Screenshot(window,Path.Combine(directory,"02-spread-ltr.png"));
    window.Reader.SetMode(2);Key(window, System.Windows.Input.Key.Left);Check(window.Reader.Progress.Page==13,"RTL left arrow moves forward");Key(window,System.Windows.Input.Key.Right);Check(window.Reader.Progress.Page==11,"RTL right arrow moves backward");await Task.Delay(300);Screenshot(window,Path.Combine(directory,"03-spread-rtl.png"));
    var slider=window.PageProgressControl;window.UpdateLayout();slider.ApplyTemplate();var track=(Track)slider.Template.FindName("PART_Track",slider);
    Check(slider.IsDirectionReversed&&track.ValueFromPoint(new Point(0,0))>track.ValueFromPoint(new Point(track.ActualWidth,0)),"RTL progress physically maps later pages to the left");
    slider.Value=5;Check(window.Reader.Progress.Page==4,"RTL slider value jumps to the correct actual page");window.Reader.Jump(11);
    window.State.Save();var savedSpread=Settings.Load();window.Reader.Open(a,savedSpread.Get(a));window.Reader.Turn(1);window.Reader.Turn(-1);Check(window.Reader.Progress.Page==11,"spread pairing anchor survives application state reload");
    window.Reader.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice,Environment.TickCount,-120){RoutedEvent=Mouse.MouseWheelEvent});Check(window.Reader.Progress.Page==13,"wheel down moves forward in RTL");
    window.Reader.SetMode(0);window.Reader.Jump(7);Check(window.Reader.VisibleCount==1,"single image mode live");window.UpdateLayout();Check(!slider.IsDirectionReversed&&track.ValueFromPoint(new Point(0,0))<track.ValueFromPoint(new Point(track.ActualWidth,0)),"single-page mode restores left-to-right progress");await Task.Delay(300);Screenshot(window,Path.Combine(directory,"04-single.png"));
    var toon=scan.Books.First(b=>b.Id==nested);await window.OpenBook(toon);window.Reader.SetMode(3);window.Reader.Jump(2);window.Reader.Scroll(200);Check(window.Reader.Progress.Page==2&&window.Reader.Progress.Fraction>0,"webtoon stores position within tall page");double fraction=window.Reader.Progress.Fraction;window.Reader.SetZoom(1.2);Check(Math.Abs(window.Reader.Progress.Fraction-fraction)<.001,"webtoon zoom preserves reading anchor");await Task.Delay(600);Screenshot(window,Path.Combine(directory,"05-webtoon.png"));
    window.Reader.SetOffset(double.MaxValue);Check(Math.Abs(window.Reader.Offset-Math.Max(0,window.Reader.Extent-window.Reader.ActualHeight))<1,"webtoon lower scroll boundary");window.Reader.SetOffset(-100);Check(window.Reader.Offset==0,"webtoon upper scroll boundary");
    Key(window,System.Windows.Input.Key.B);Check(window.Reader.Progress.Bookmarks.Contains(window.Reader.Progress.Page),"bookmark keyboard add");Key(window,System.Windows.Input.Key.B);Check(!window.Reader.Progress.Bookmarks.Contains(window.Reader.Progress.Page),"bookmark keyboard remove");
    window.Reader.Jump(2);window.Reader.Scroll(150);int savedPage=window.Reader.Progress.Page;double savedFraction=window.Reader.Progress.Fraction;window.State.Save();var reload=Settings.Load();window.Reader.Open(toon,reload.Get(toon));Check(window.Reader.Progress.Page==savedPage&&Math.Abs(window.Reader.Progress.Fraction-savedFraction)<.001,"actual webtoon page and in-page position reopen");
    Check(!slider.IsDirectionReversed,"webtoon restores normal page progress direction");
    window.ReadingActivity(true);for(int i=0;i<30&&(!window.ReadingUiHidden||window.ReadingChromeVisible);i++)await Task.Delay(200);Check(window.ReadingUiHidden&&!window.ReadingChromeVisible,"reading UI fades out after three idle seconds");window.UpdateLayout();Check(window.Reader.Progress.Page==savedPage&&Math.Abs(window.Reader.Progress.Fraction-savedFraction)<.001,"webtoon reading anchor remains stable when UI hides");Screenshot(window,Path.Combine(directory,"07-idle-hidden.png"));
    window.ReadingPointerAt(new Point(400,250));Check(window.ReadingUiHidden,"moving within the picture does not reveal reading chrome");window.ReadingPointerAt(new Point(400,10));Check(!window.ReadingUiHidden,"top edge reveals reading controls");
    slider.RaiseEvent(new DragStartedEventArgs(0,0){RoutedEvent=Thumb.DragStartedEvent});window.ReadingActivity(true);await Task.Delay(3300);Check(!window.ReadingUiHidden,"active progress dragging prevents timed UI hiding");slider.RaiseEvent(new DragCompletedEventArgs(0,0,false){RoutedEvent=Thumb.DragCompletedEvent});window.ReadingActivity(true);Check(!window.ReadingProgressDragging&&window.ReadingIdleTimerActive,"drag state clears and idle timer restarts");window.HideReadingChromeForTest();Key(window,System.Windows.Input.Key.Tab);Check(!window.ReadingUiHidden,"Tab restores hidden reading UI for keyboard users");
    Key(window,System.Windows.Input.Key.F11);Check(window.WindowStyle==WindowStyle.None,"fullscreen enters without chrome");Key(window,System.Windows.Input.Key.Escape);Check(window.WindowStyle!=WindowStyle.None&&window.Reader.Book!=null,"escape exits fullscreen while keeping book open");window.Left=-20000;window.Top=-20000;
    Key(window,System.Windows.Input.Key.F11);window.ReadingPointerAt(new Point(400,10));Check(!window.ReadingUiHidden&&window.WindowStyle==WindowStyle.None,"fullscreen edge reveals controls without leaving fullscreen");Key(window,System.Windows.Input.Key.Escape);window.Left=-20000;window.Top=-20000;
    window.Width=960;window.Height=640;window.Reader.SetMode(1);await Task.Delay(200);Screenshot(window,Path.Combine(directory,"06-small-window.png"));
    window.ReadingActivity(true);for(int i=0;i<30&&!window.ReadingUiHidden;i++)await Task.Delay(200);Check(window.ReadingUiHidden,"LTR reading supports idle hiding");Key(window,System.Windows.Input.Key.Escape);Check(window.Reader.Book==null&&!window.ReadingUiHidden,"return to bookshelf always restores all controls");
    var many=Enumerable.Range(0,120).Select(i=>new Book{Id="shelf-demo-"+i,SourceKey="local:DEMO",SourceName="demo",RelativePath="",Title=(i+1).ToString("000")+" · "+new[]{"森林来信","雨后的城市","夜行列车"}[i%3],CreatedUtc=new DateTime(2022,1,1).AddDays(i),Pages=new List<Page>{i%3==0?a.Pages[0]:i%3==1?a.Pages[7]:toon.Pages[2]}}).ToList();
    window.Width=1220;window.Height=820;window.ShelfSortControl.SelectedIndex=0;window.SetShelfGrouped(false);window.SetTestBooks(many);await Task.Delay(1200);window.UpdateLayout();
    var gridShelf=window.ShelfControl;Check(gridShelf.BookCount==120,"continuous-grid includes all 120 books without pagination");Check(gridShelf.RealizedCount<60,"continuous-grid realizes a bounded viewport rather than the whole library");
    var rectangles=gridShelf.CardBounds;Check(rectangles.All(r=>r.Width==164&&r.Height==284),"all portrait landscape and long covers use identical fixed card dimensions"); int columns=rectangles.Select(r=>r.X).Distinct().Count();Check(rectangles.Take(columns).All(r=>r.Y==0)&&rectangles[columns].Y==302,"books form aligned rows in sorting order");
    bool overlap=false;for(int i=0;i<rectangles.Length;i++)for(int j=i+1;j<rectangles.Length;j++)if(rectangles[i].IntersectsWith(rectangles[j]))overlap=true;Check(!overlap,"gridShelf card rectangles never overlap");Screenshot(window,Path.Combine(directory,"08-continuous-grid.png"));
    gridShelf.Scroller.ScrollToVerticalOffset(2200);await Task.Delay(500);Check(gridShelf.Scroller.VerticalOffset>1000&&gridShelf.RealizedIndices.Max()>24,"continuous scroll reaches books beyond the former first page");double shelfOffset=gridShelf.Scroller.VerticalOffset;
    await window.OpenBook(a);Key(window,System.Windows.Input.Key.Escape);await Task.Delay(200);Check(Math.Abs(gridShelf.Scroller.VerticalOffset-shelfOffset)<3,"return from reader preserves continuous-grid scroll position");
    for(int i=0;i<4;i++){gridShelf.Scroller.ScrollToEnd();await Task.Delay(150);}Check(gridShelf.RealizedIndices.Contains(119),"continuous scroll reaches the final book");Check(gridShelf.RealizedCount<60,"scrolling to bottom keeps realized card count bounded");
    window.ShelfSearch.Text="120";await Task.Delay(200);Check(gridShelf.BookCount==1&&gridShelf.Scroller.VerticalOffset==0,"continuous-grid search filters and returns to top");window.ShelfSearch.Clear();await Task.Delay(200);Check(gridShelf.BookCount==120,"clearing search restores the full continuous-grid");
    // CI desktops may cap both window sizes at the same monitor width. Constrain
    // the live shelf viewport directly so this checks responsive layout everywhere.
    window.Width=960;gridShelf.Width=400;await Task.Delay(200);Check(gridShelf.CardBounds.Select(r=>r.X).Distinct().Count()<rectangles.Select(r=>r.X).Distinct().Count(),"continuous-grid column count adapts to a narrower viewport");Screenshot(window,Path.Combine(directory,"09-continuous-grid-narrow.png"));gridShelf.Width=double.NaN;
    string panoramaPath=Path.Combine(directory,"panorama.png");Art(panoramaPath,1,1800,300,Color.FromRgb(40,110,90));var panorama=new Page{Path=panoramaPath};panorama.ReadInfo();window.Width=2200;window.Height=1400;window.SetTestBooks(Enumerable.Range(0,240).Select(i=>new Book{Id="wide-shelf-"+i,SourceKey="local:DEMO",SourceName="demo",RelativePath="",Title="横图 "+i,Pages=new List<Page>{panorama}}).ToList());await Task.Delay(200);for(int i=0;i<100&&!gridShelf.VisibleCoversReady;i++)await Task.Delay(100);Check(gridShelf.RealizedCount<120&&gridShelf.VisibleCoversReady,"large viewport loads all visible covers with bounded realization (realized="+gridShelf.RealizedCount+", ready="+gridShelf.VisibleCoversReady+")");
    var mixedBooks=new List<Book>{
     new Book{Id="mixed-root",Title="作品A",SourceKey="local:MIX",SourceName="MIX",RelativePath="作品A",Pages=new List<Page>{a.Pages[0]}},
     new Book{Id="mixed-vol",Title="第01卷",SourceKey="local:MIX",SourceName="MIX",RelativePath="作品A/第01卷",Pages=new List<Page>{a.Pages[1]}}
    };
    window.SetShelfGrouped(true);window.SetTestBooks(mixedBooks);window.SelectShelfNode("local:MIX|作品A");
    Check(window.ShelfItems.Any(b=>b.Title=="作品A"&&b.IsCurrentFolderBook)&&window.ShelfItems.Any(b=>b.Title=="第01卷"&&b.GroupId==null),"mixed folder keeps its own book and flattens its leaf child");
    window.SetTestBooks(scan.Books);window.SetShelfGrouped(false);
    var showcase=new List<Book>();
    showcase.Add(new Book{Id="show-a",Title="作品A",SourceKey="local:SHOW",SourceName="漫画库",RelativePath="作品A",CreatedUtc=new DateTime(2023,1,1),Pages=new List<Page>{a.Pages[0]}});
    for(int s=0;s<2;s++)for(int v=0;v<4;v++){string series="作品"+(char)('A'+s),volume="第0"+(v+1)+"卷";showcase.Add(new Book{Id="show-"+s+"-"+v,Title=volume,SourceKey="local:SHOW",SourceName="漫画库",RelativePath=series+"/"+volume,CreatedUtc=new DateTime(2023,2,1).AddDays(s*10+v),Pages=new List<Page>{a.Pages[(s*4+v+1)%16]}});showcase.Add(new Book{Id="show-"+s+"-"+v+"-c",Title="第01话",SourceKey="local:SHOW",SourceName="漫画库",RelativePath=series+"/"+volume+"/第01话",CreatedUtc=new DateTime(2023,2,2).AddDays(s*10+v),Pages=new List<Page>{a.Pages[(s*4+v+2)%16]}});}
    window.Width=1220;window.Height=820;window.SetShelfGrouped(true);window.SetTestBooks(showcase);window.SelectShelfNode("local:SHOW|作品A");window.RevealSidebar();await Task.Delay(500);Screenshot(window,Path.Combine(directory,"13-tree-wide.png"));window.CollapseSidebar();
    window.SetTestBooks(scan.Books);window.SetShelfGrouped(false);
    window.SetTestBooks(new List<Book>());await Task.Delay(300);Check(window.ShelfControl.BookCount==0,"empty library shows the empty state");Screenshot(window,Path.Combine(directory,"12-empty.png"));window.SetTestBooks(scan.Books);
    window.Width=1220;window.Height=820;await window.OpenBook(a);window.Reader.SetMode(3);window.Reader.Jump(5);var readingView=window.Reader;int languagePage=readingView.Progress.Page;double languageFraction=readingView.Progress.Fraction;    window.State.DefaultMode=2;window.State.AutoHide=false;window.ChangeLanguage("en");await Task.Delay(200);
    Check(L10n.T("设置")=="Settings"&&Settings.Load().Language=="en","imported English catalog and language preference persist");Check(window.Reader==readingView&&readingView.Book==a&&readingView.Progress.Page==languagePage&&Math.Abs(readingView.Progress.Fraction-languageFraction)<.001,"English switch preserves live reader and reading position");Check(window.State.DefaultMode==2,"changing current book mode does not overwrite new-book default");
    var closeSettings=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(350)};closeSettings.Tick+=(s,e)=>{foreach(Window dialog in Application.Current.Windows.Cast<Window>().ToArray())if(dialog!=window&&dialog.Title==L10n.T("设置")){dialog.Close();closeSettings.Stop();}};closeSettings.Start();window.SettingsDialog();Check(!closeSettings.IsEnabled,"actual English settings dialog opens and closes");
    window.ChangeLanguage("zh");Check(!L10n.English&&Settings.Load().Language=="zh"&&window.Reader==readingView&&readingView.Progress.Page==languagePage,"Chinese switch preserves live reading position");Check(SupportLinks.Kofi=="https://ko-fi.com/gdbkf"&&SupportLinks.Afdian=="","sponsorship uses confirmed Ko-fi only");Check(Settings.Load().AutoHide==false,"auto-hide preference persists across language changes");
    Key(window,System.Windows.Input.Key.Escape);await Task.Delay(400);window.SetLight(true);await Task.Delay(400);Screenshot(window,Path.Combine(directory,"11-light.png"));window.ChangeLanguage("en");await Task.Delay(400);Screenshot(window,Path.Combine(directory,"10-english.png"));window.ChangeLanguage("zh");window.SetLight(false);await Task.Delay(200);
    Check(window.ShelfRefreshControl!=null&&window.ShelfRefreshControl.IsVisible,"refresh button is visible on the shelf toolbar");
    window.Width=960;window.UpdateLayout();await Task.Delay(150);
    Check(window.ShelfRefreshControl.IsVisible,"refresh button stays visible on narrow windows without sidebar");
    window.Width=1220;window.UpdateLayout();
    string watchRoot=Path.Combine(directory,"watch-library");string vol1=Path.Combine(watchRoot,"Vol 01");Directory.CreateDirectory(vol1);Art(Path.Combine(vol1,"1.png"),1,600,900,Color.FromRgb(50,100,90));
    window.State.Roots.Clear();window.State.Roots.Add(watchRoot);window.SetShelfGrouped(false);await window.Scan();
    Check(window.ShelfControl.BookCount==1,"initial scan discovers existing folder");
    string volF5=Path.Combine(watchRoot,"Vol 01b");Directory.CreateDirectory(volF5);Art(Path.Combine(volF5,"1.png"),1,600,900,Color.FromRgb(60,110,90));
    window.ShelfSearch.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(window),Environment.TickCount,System.Windows.Input.Key.F5){RoutedEvent=Keyboard.PreviewKeyDownEvent});
    for(int i=0;i<50&&window.ShelfControl.BookCount<2;i++)await Task.Delay(100);
    Check(window.ShelfControl.BookCount==2,"F5 triggers library refresh even when search box has focus");
    FolderPicker.IFileDialog nativePicker;
    Check(FolderPicker.TryCreateNativePicker("Select folder",watchRoot,out nativePicker)&&nativePicker!=null,"native Explorer folder picker initializes with address bar and search support");
    uint pickerOptions;nativePicker.GetOptions(out pickerOptions);Check((pickerOptions&0x20)!=0,"native folder picker sets FOS_PICKFOLDERS");
    if(System.Runtime.InteropServices.Marshal.IsComObject(nativePicker))System.Runtime.InteropServices.Marshal.FinalReleaseComObject(nativePicker);
    string shareDirA=Path.Combine(directory,"share-a"),shareDirB=Path.Combine(directory,"share-b"),shareDirC=Path.Combine(directory,"share-c");
    Directory.CreateDirectory(shareDirA);Directory.CreateDirectory(shareDirB);Directory.CreateDirectory(shareDirC);
    var shareConfig=new ShareConfig();
    shareConfig.SyncDefaultRoots(new[]{shareDirA,shareDirB,zipPath,Path.GetPathRoot(shareDirA),Path.Combine(directory,"missing-share")});
    Check(shareConfig.roots.Count==2&&shareConfig.roots.Any(r=>string.Equals(r.path,shareDirA,StringComparison.OrdinalIgnoreCase))&&shareConfig.roots.Any(r=>string.Equals(r.path,shareDirB,StringComparison.OrdinalIgnoreCase)),"wireless sharing seeds valid imported library folders by default and skips archives or drive roots");
    shareConfig.RemoveRoot(shareDirA);
    var reloadedShare=ShareConfig.Load();
    reloadedShare.SyncDefaultRoots(new[]{shareDirA,shareDirB,shareDirC});
    Check(!reloadedShare.roots.Any(r=>string.Equals(r.path,shareDirA,StringComparison.OrdinalIgnoreCase))&&reloadedShare.roots.Any(r=>string.Equals(r.path,shareDirB,StringComparison.OrdinalIgnoreCase))&&reloadedShare.roots.Any(r=>string.Equals(r.path,shareDirC,StringComparison.OrdinalIgnoreCase)),"removed default share folders stay deleted across reopen while newly imported folders are seeded");
    reloadedShare.AddRoot(shareDirA);
    Check(reloadedShare.roots.Any(r=>string.Equals(r.path,shareDirA,StringComparison.OrdinalIgnoreCase)),"manually re-adding a dismissed folder restores it to sharing roots");
    window.EnableWatchersForTest();
    string vol2=Path.Combine(watchRoot,"Vol 02");Directory.CreateDirectory(vol2);Art(Path.Combine(vol2,"1.png"),2,600,900,Color.FromRgb(80,120,90));
    for(int i=0;i<50&&window.ShelfControl.BookCount<3;i++)await Task.Delay(100);
    Check(window.ShelfControl.BookCount==3&&window.ShelfItems.Any(b=>b.Title=="Vol 02"),"new folder added after startup refreshes automatically");
    await window.OpenBook(window.ShelfItems.First(b=>b.Title=="Vol 01"));
    string vol3=Path.Combine(watchRoot,"Vol 03");Directory.CreateDirectory(vol3);Art(Path.Combine(vol3,"1.png"),3,600,900,Color.FromRgb(100,120,140));
    await Task.Delay(1100);
    Check(window.Reader.Book!=null,"background folder creation does not interrupt active reading");
    Key(window,System.Windows.Input.Key.Escape);
    for(int i=0;i<50&&window.ShelfControl.BookCount<4;i++)await Task.Delay(100);
    Check(window.ShelfControl.BookCount==4&&window.ShelfItems.Any(b=>b.Title=="Vol 03"),"deferred folder refresh applies upon returning to the shelf");
    string penRoot=Path.Combine(directory,"pen-library");
    string arc1Ch1=Path.Combine(penRoot,"Arc 1","Ch 01"),arc1Ch2=Path.Combine(penRoot,"Arc 1","Ch 02"),arc2Ch1=Path.Combine(penRoot,"Arc 2","Ch 01");
    Directory.CreateDirectory(arc1Ch1);Directory.CreateDirectory(arc1Ch2);Directory.CreateDirectory(arc2Ch1);
    for(int i=1;i<=3;i++)Art(Path.Combine(arc1Ch1,i+".png"),i,600,900,Color.FromRgb(40,(byte)(80+i*10),90));
    for(int i=1;i<=2;i++)Art(Path.Combine(arc1Ch2,i+".png"),i,600,900,Color.FromRgb(60,(byte)(80+i*10),110));
    for(int i=1;i<=2;i++)Art(Path.Combine(arc2Ch1,i+".png"),i,600,900,Color.FromRgb(80,(byte)(80+i*10),130));
    window.State.Roots.Clear();window.State.Roots.Add(penRoot);window.State.DefaultMode=0;window.State.FolderPenetration=true;
    window.SetShelfGrouped(true);window.SelectShelfNode(null);await window.Scan();
    window.SelectShelfNode("local:"+penRoot.ToUpperInvariant()+"|Arc 1");
    await Task.Delay(150);
    var ch1CardMenu=window.ShelfControl.CardContextMenu(0);
    Check(ch1CardMenu!=null&&ch1CardMenu.Items.OfType<System.Windows.Controls.MenuItem>().Any(m=>Equals(m.Header,L10n.T("删除文件夹…"))),"book card exposes right-click delete folder menu");
    await window.OpenBook(window.ShelfItems.First(b=>b.Title=="Ch 01"));
    window.Reader.SetMode(0);window.Reader.Jump(2);
    Key(window,System.Windows.Input.Key.Right);
    Check(window.Reader.Book.Id==arc1Ch1&&window.ReaderNoticeVisible&&window.ReaderNoticeText.Contains("Ch 02"),"first turn at end catches with visible next-book prompt");
    Key(window,System.Windows.Input.Key.Right);
    Check(window.Reader.Book.Id==arc1Ch1,"rapid repeat within cooldown stays caught at boundary");
    await Task.Delay(300);
    Key(window,System.Windows.Input.Key.Right);
    for(int i=0;i<50&&window.Reader.Book.Id!=arc1Ch2;i++)await Task.Delay(100);
    Check(window.Reader.Book.Id==arc1Ch2&&window.Reader.Progress.Page==0&&window.ReaderNoticeVisible&&window.ReaderNoticeText.Contains("Ch 02"),"second turn after pause penetrates into next book and shows entered notice");
    window.Reader.SetMode(0);window.Reader.Jump(1);
    Key(window,System.Windows.Input.Key.Right);
    Check(window.Reader.Book.Id==arc1Ch2,"first turn at folder boundary catches before crossing folder");
    await Task.Delay(300);
    Key(window,System.Windows.Input.Key.Right);
    for(int i=0;i<50&&window.Reader.Book.Id!=arc2Ch1;i++)await Task.Delay(100);
    Check(window.Reader.Book.Id==arc2Ch1&&window.Reader.Progress.Page==0,"second turn penetrates across sibling folder into next book");
    Key(window,System.Windows.Input.Key.Left);
    Check(window.Reader.Book.Id==arc2Ch1,"first backward turn at page 1 catches before returning to previous book");
    await Task.Delay(300);
    Key(window,System.Windows.Input.Key.Left);
    for(int i=0;i<50&&window.Reader.Book.Id!=arc1Ch2;i++)await Task.Delay(100);
    Check(window.Reader.Book.Id==arc1Ch2&&window.Reader.Progress.Page==1,"second backward turn penetrates to previous book last page");
    window.State.FolderPenetration=false;
    window.Reader.Turn(1);await Task.Delay(250);
    Check(window.Reader.Book.Id==arc1Ch2,"disabling folder penetration stays on current book at end");
    window.State.FolderPenetration=true;
    window.Reader.SetMode(3);window.UpdateLayout();window.Reader.SetOffset(double.MaxValue);
    window.Reader.Turn(1);
    Check(window.Reader.Book.Id==arc1Ch2,"first webtoon bottom turn catches with prompt");
    await Task.Delay(300);
    window.Reader.Turn(1);
    for(int i=0;i<50&&window.Reader.Book.Id!=arc2Ch1;i++)await Task.Delay(100);
    Check(window.Reader.Book.Id==arc2Ch1,"second webtoon bottom turn penetrates into next book");
    Key(window,System.Windows.Input.Key.Escape);await Task.Delay(150);
    window.SelectShelfNode("local:"+penRoot.ToUpperInvariant()+"|");await Task.Delay(150);
    var arc1Card=window.ShelfItems.First(b=>b.GroupId!=null&&b.Title=="Arc 1");
    var folderCardMenu=window.ShelfControl.CardContextMenu(0);
    Check(folderCardMenu!=null&&folderCardMenu.Items.OfType<System.Windows.Controls.MenuItem>().Any(m=>Equals(m.Header,L10n.T("删除文件夹…"))),"folder card exposes right-click delete folder menu");
    bool deletedFolder=await window.DeleteBookTarget(arc1Card,false);
    Check(deletedFolder&&!Directory.Exists(Path.Combine(penRoot,"Arc 1"))&&window.ShelfItems.Count==1&&window.ShelfItems[0].Title=="Arc 2","right-click delete removes folder card and its books from disk and shelf");
    window.SelectShelfNode("local:"+penRoot.ToUpperInvariant()+"|Arc 2");await Task.Delay(150);
    bool deletedBook=await window.DeleteBookTarget(window.ShelfItems[0],false);
    Check(deletedBook&&!Directory.Exists(arc2Ch1)&&window.ShelfItems.Count==0,"right-click delete removes leaf book folder from disk and shelf");
    string scrollRoot=Path.Combine(directory,"scroll-delete-library");
    for(int i=1;i<=45;i++){string d=Path.Combine(scrollRoot,"Book "+i.ToString("000"));Directory.CreateDirectory(d);Art(Path.Combine(d,"1.png"),i,600,900,Color.FromRgb(45,95,85));}
    window.State.Roots.Clear();window.State.Roots.Add(scrollRoot);window.SetShelfGrouped(false);await window.Scan();
    window.ShelfControl.Scroller.ScrollToVerticalOffset(600);await Task.Delay(200);
    double offsetBeforeDelete=window.ShelfControl.Scroller.VerticalOffset;
    Check(offsetBeforeDelete>400,"scrolled down shelf before deleting folder");
    var targetToDelete=window.ShelfItems[20];
    bool deletedMid=await window.DeleteBookTarget(targetToDelete,false);
    await Task.Delay(100);
    Check(deletedMid&&Math.Abs(window.ShelfControl.Scroller.VerticalOffset-offsetBeforeDelete)<5,"deleting folder preserves shelf scroll position instead of jumping to top");
    string hierRoot=Path.Combine(directory,"hierarchy-sort-mode");
    string bigA=Path.Combine(hierRoot,"BigFolder","SubA","Book1");
    string bigB=Path.Combine(hierRoot,"BigFolder","SubB","Book2");
    string bigC=Path.Combine(hierRoot,"BigFolder","SubA","Book0");
    Directory.CreateDirectory(bigA);Directory.CreateDirectory(bigB);Directory.CreateDirectory(bigC);
    Art(Path.Combine(bigA,"1.png"),1,600,900,Color.FromRgb(40,80,100));
    Art(Path.Combine(bigB,"1.png"),2,600,900,Color.FromRgb(60,90,110));
    Art(Path.Combine(bigC,"1.png"),3,600,900,Color.FromRgb(80,100,120));
    Directory.SetCreationTimeUtc(bigA,new DateTime(2020,1,1,0,0,0,DateTimeKind.Utc));
    Directory.SetCreationTimeUtc(bigC,new DateTime(2023,1,1,0,0,0,DateTimeKind.Utc));
    Directory.SetCreationTimeUtc(bigB,new DateTime(2022,1,1,0,0,0,DateTimeKind.Utc));
    Directory.SetCreationTimeUtc(Path.Combine(hierRoot,"BigFolder","SubA"),new DateTime(2021,1,1,0,0,0,DateTimeKind.Utc));
    Directory.SetCreationTimeUtc(Path.Combine(hierRoot,"BigFolder","SubB"),new DateTime(2024,1,1,0,0,0,DateTimeKind.Utc));
    window.State.Roots.Clear();window.State.Roots.Add(hierRoot);window.State.FolderSorts.Clear();window.State.FolderModes.Clear();
    window.State.DefaultMode=1;window.ShelfSortControl.SelectedIndex=3;window.SetShelfGrouped(true);window.SelectShelfNode(null);await window.Scan();
    Check(window.FolderModeControl.Visibility==Visibility.Collapsed,"folder mode button is hidden at top root");
    string bigKey="local:"+hierRoot.ToUpperInvariant()+"|BIGFOLDER";
    string subAKey="local:"+hierRoot.ToUpperInvariant()+"|BIGFOLDER/SUBA";
    string subBKey="local:"+hierRoot.ToUpperInvariant()+"|BIGFOLDER/SUBB";
    window.SelectShelfNode(bigKey);
    Check(window.FolderModeControl.Visibility==Visibility.Visible,"folder mode button is visible inside a folder");
    Check(window.ShelfSortControl.SelectedIndex==3,"folder initially inherits default creation-time sort");
    window.ShelfSortControl.SelectedIndex=0;
    Check(window.ShelfItems.Select(x=>x.Title).SequenceEqual(new[]{"SubA","SubB"})&&window.State.ShelfSort==3,"changing big folder sort to name updates its items without overwriting default sort");
    window.SelectShelfNode(subAKey);
    Check(window.ShelfSortControl.SelectedIndex==3&&window.ShelfItems.Select(x=>x.Title).SequenceEqual(new[]{"Book0","Book1"}),"child subfolder retains original creation-time sort independently of parent folder sort");
    window.SelectShelfNode(bigKey);
    Check(window.ShelfSortControl.SelectedIndex==0,"returning to big folder restores its independent name sort");
    window.SelectShelfNode(null);
    Check(window.ShelfSortControl.SelectedIndex==3,"returning to top root restores default creation-time sort");
    window.State.Save();
    Check(Settings.Load().GetSort(bigKey)==0&&Settings.Load().GetSort(subAKey)==3,"per-level independent folder sorts persist across reload");
    window.State.Books[bigC]=new Progress{Mode=0};
    window.ApplyFolderModeForTest(subBKey,2);
    window.ApplyFolderModeForTest(bigKey,3);
    Check(window.State.Get(new Book{Id=bigC,SourceKey="local:"+hierRoot.ToUpperInvariant(),RelativePath="BigFolder/SubA/Book0"}).Mode==3,"folder reading mode overrides existing book progress");
    Check(window.State.Get(new Book{Id=bigB,SourceKey="local:"+hierRoot.ToUpperInvariant(),RelativePath="BigFolder/SubB/Book2"}).Mode==3,"parent folder reading mode overrides prior subfolder mode setting");
    var futureSubBook=new Book{Id=Path.Combine(hierRoot,"BigFolder","SubC","Future"),SourceKey="local:"+hierRoot.ToUpperInvariant(),RelativePath="BigFolder/SubC/Future",Pages=new List<Page>{new Page{Path="f.png"}}};
    Check(window.State.Get(futureSubBook).Mode==3,"new books under any subfolder inherit overridden parent folder mode");
    window.SelectShelfNode("local:"+hierRoot.ToUpperInvariant()+"|");await Task.Delay(150);
    var bigCardMenu=window.ShelfControl.CardContextMenu(0);
    var modeSubmenu=bigCardMenu==null?null:bigCardMenu.Items.OfType<System.Windows.Controls.MenuItem>().FirstOrDefault(m=>Equals(m.Header,L10n.T("看图模式")));
    Check(modeSubmenu!=null&&modeSubmenu.Items.OfType<System.Windows.Controls.MenuItem>().Count()>=4,"folder card context menu includes reading mode submenu");
    var beforeRefreshHost=window.ShelfControl.CardHost(0);
    window.SetRefreshingLocalForTest(true);
    var unrelatedToOpen=window.ShelfItems.SelectMany(b=>b.GroupId==null?new[]{b}:new Book[0]).FirstOrDefault();
    if(unrelatedToOpen==null){
     window.SelectShelfNode(subAKey);await Task.Delay(120);
     beforeRefreshHost=window.ShelfControl.CardHost(0);
     unrelatedToOpen=window.ShelfItems.First(b=>b.Title=="Book0");
    }
    window.SetShelfBooksNoopForTest();
    Check(ReferenceEquals(beforeRefreshHost,window.ShelfControl.CardHost(0)),"re-rendering shelf with unchanged visible cards preserves realized card elements");
    await window.OpenBook(unrelatedToOpen);
    Check(window.Reader.Book!=null&&window.Reader.Book.Id==unrelatedToOpen.Id,"opening unrelated book is not blocked while background directory refresh is active");
    window.SetRefreshingLocalForTest(false);
    Key(window,System.Windows.Input.Key.Escape);await Task.Delay(120);
    window.EnableWatchersForTest();
    string dlFolder=Path.Combine(hierRoot,"BigFolder","SubB","Downloading");
    Directory.CreateDirectory(dlFolder);
    Art(Path.Combine(dlFolder,"1.png"),1,600,900,Color.FromRgb(90,90,120));
    File.WriteAllBytes(Path.Combine(dlFolder,"2.png.part"),new byte[]{1,2,3});
    for(int burst=0;burst<10;burst++)File.WriteAllBytes(Path.Combine(dlFolder,"tmp_"+burst+".tmp"),new byte[]{1});
    bool deletedSubB=await window.DeleteBookTarget(new Book{Id=Path.Combine(hierRoot,"BigFolder","SubB","Book2"),Folder=Path.Combine(hierRoot,"BigFolder","SubB","Book2"),Pages=new List<Page>{new Page{Path=Path.Combine(hierRoot,"BigFolder","SubB","Book2","1.png")}}},false);
    var openRightAfterDelete=window.ShelfItems.First(b=>b.Title=="Book1");
    await window.OpenBook(openRightAfterDelete);
    Check(deletedSubB&&window.Reader.Book!=null&&window.Reader.Book.Id==openRightAfterDelete.Id,"opening unrelated book immediately after deleting a folder succeeds without getting stuck");
    Key(window,System.Windows.Input.Key.Escape);await Task.Delay(120);
    window.Close();window=null;lines.Add("RESULT: ALL TESTS PASSED");File.WriteAllLines(Path.Combine(directory,"test-results.txt"),lines);return 0;
   }catch(Exception e){lines.Add(e.ToString());File.WriteAllLines(Path.Combine(directory,"test-results.txt"),lines);if(window!=null)window.Close();return 1;}
  }
 }
}
