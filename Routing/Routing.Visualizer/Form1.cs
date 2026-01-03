using Routing.Abstractions;
using Routing.Core;
using System.Drawing.Drawing2D;

namespace Routing.Visualizer;

public sealed partial class Form1 : Form, INetworkVisualizer
{
    private List<Router> _routers = new();
    private readonly Dictionary<string, Point> _nodePositions = new();
    private string? _currentPacketRouterId;
    
    private readonly System.Windows.Forms.Timer _animationTimer;
    private float _pulseRadius;
    private bool _pulseGrowing = true;

    public Form1()
    {
        Text = "Cyber-Net Simulator 2026";
        Size = new Size(1000, 750);
        DoubleBuffered = true;
        BackColor = Color.FromArgb(20, 20, 30);
        StartPosition = FormStartPosition.CenterScreen;
        
        _animationTimer = new System.Windows.Forms.Timer();
        _animationTimer.Interval = 30;
        _animationTimer.Tick += (_, _) => { UpdatePulse(); this.Invalidate(); };
        _animationTimer.Start();
        
        _nodePositions["R1"] = new Point(150, 150);
        _nodePositions["R2"] = new Point(400, 150);
        _nodePositions["R3"] = new Point(650, 150);
        _nodePositions["R4"] = new Point(900, 150);
        
        _nodePositions["R5"] = new Point(150, 450);
        _nodePositions["R6"] = new Point(400, 450);
        _nodePositions["R7"] = new Point(650, 450);
        _nodePositions["R8"] = new Point(900, 450);
    }

    private void UpdatePulse()
    {
        if (_pulseGrowing)
        {
            _pulseRadius += 0.8f;
            if (_pulseRadius > 15) _pulseGrowing = false;
        }
        else
        {
            _pulseRadius -= 0.8f;
            if (_pulseRadius < 0) _pulseGrowing = true;
        }
    }

    public void UpdateTopology(List<Router> routers) => SafeUpdate(() => _routers = routers);
    public void AnimatePacket(string currentRouterId) => SafeUpdate(() => _currentPacketRouterId = currentRouterId);

    private void SafeUpdate(Action action)
    {
        if (InvokeRequired)
            try { Invoke((() => { action(); Invalidate(); })); }
            catch
            {
                // ignored
            }
        else
        {
            action();
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        
        DrawGrid(g);
        
        Pen linkPen = new Pen(Color.FromArgb(60, 255, 255, 255), 2);
        Font costFont = new Font("Consolas", 9, FontStyle.Regular);
        Font nameFont = new Font("Segoe UI", 10, FontStyle.Bold);
        
        foreach (var router in _routers)
        {
            if (!_nodePositions.TryGetValue(router.Id, out var p1)) continue;

            foreach (var link in router.Neighbors)
            {
                if (!_nodePositions.TryGetValue(link.DestinationId, out var p2)) continue;

                g.DrawLine(linkPen, p1, p2);
                
                int midX = (p1.X + p2.X) / 2;
                int midY = (p1.Y + p2.Y) / 2;
                Rectangle costRect = new Rectangle(midX - 10, midY - 8, 20, 16);
                
                using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
                {
                    g.FillRectangle(bgBrush, costRect);
                }
                g.DrawString(link.Cost.ToString(), costFont, Brushes.Gray, costRect, new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
            }
        }
        
        int r = 28;
        foreach (var kvp in _nodePositions)
        {
            string id = kvp.Key;
            Point p = kvp.Value;
            bool isActive = (id == _currentPacketRouterId);
            
            if (isActive)
            {
                float glowSize = r + _pulseRadius;
                using SolidBrush glowBrush = new SolidBrush(Color.FromArgb(100, 255, 50, 50));
                g.FillEllipse(glowBrush, p.X - glowSize, p.Y - glowSize, glowSize * 2, glowSize * 2);
            }
            
            Color centerColor = isActive ? Color.FromArgb(255, 69, 58) : Color.FromArgb(30, 30, 45);
            Color borderColor = isActive ? Color.White : Color.FromArgb(0, 200, 255);
            
            Rectangle nodeRect = new Rectangle(p.X - r, p.Y - r, r * 2, r * 2);
            using (SolidBrush nodeBrush = new SolidBrush(centerColor))
            {
                g.FillEllipse(nodeBrush, nodeRect);
            }
            
            using (Pen borderPen = new Pen(borderColor, 2))
            {
                g.DrawEllipse(borderPen, nodeRect);
            }

            g.DrawString(id, nameFont, isActive ? Brushes.White : Brushes.Cyan, nodeRect, new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
        }
    }

    private void DrawGrid(Graphics g)
    {
        using Pen gridPen = new Pen(Color.FromArgb(15, 255, 255, 255), 1);
        for (int x = 0; x < this.Width; x += 50)
            g.DrawLine(gridPen, x, 0, x, this.Height);
            
        for (int y = 0; y < this.Height; y += 50)
            g.DrawLine(gridPen, 0, y, this.Width, y);
    }
}