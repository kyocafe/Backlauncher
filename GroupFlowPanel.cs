using System;
using System.Windows;
using System.Windows.Controls;
namespace BacklauncherApp {
// Groups remain contiguous, with their own heading, and share rows when they fit.
public class GroupFlowPanel:Panel {
 bool shareRows=true;public bool ShareRows{get{return shareRows;}set{if(shareRows==value)return;shareRows=value;InvalidateMeasure();}}
 double scale=1,cardSpacing=16,cardWidth=218;
 public double CardSpacing{get{return cardSpacing;}set{if(cardSpacing==value)return;cardSpacing=value;InvalidateMeasure();}}
 public double CardWidth{get{return cardWidth;}set{if(cardWidth==value)return;cardWidth=value;InvalidateMeasure();}}
 public double CoverScale{get{return scale;}set{if(scale==value)return;scale=value;InvalidateMeasure();}}
 protected override Size MeasureOverride(Size available){
  double width=double.IsInfinity(available.Width)?1200:Math.Max(1,available.Width),x=0,y=0,row=0;
  double slot=cardWidth*scale+cardSpacing;
  foreach(FrameworkElement block in InternalChildren){int count=(int)block.Tag;int columns=Math.Max(1,(int)Math.Floor((width-12)/slot));double desired=shareRows?Math.Min(width,Math.Min(count,columns)*slot+12):width;block.Measure(new Size(desired,double.PositiveInfinity));if(x>0&&x+desired>width+.1){x=0;y+=row;row=0;}block.SetValue(BlockWidthProperty,desired);x+=desired;row=Math.Max(row,block.DesiredSize.Height);}
  return new Size(width,y+row);
 }
 static readonly DependencyProperty BlockWidthProperty=DependencyProperty.RegisterAttached("BlockWidth",typeof(double),typeof(GroupFlowPanel),new PropertyMetadata(0.0));
 protected override Size ArrangeOverride(Size final){double x=0,y=0,row=0;foreach(FrameworkElement block in InternalChildren){double width=(double)block.GetValue(BlockWidthProperty);if(x>0&&x+width>final.Width+.1){x=0;y+=row;row=0;}block.Arrange(new Rect(x,y,width,block.DesiredSize.Height));x+=width;row=Math.Max(row,block.DesiredSize.Height);}return final;}
}
}
