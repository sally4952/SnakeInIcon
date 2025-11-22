using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SnakeInIcon
{
    public partial class Form1 : Form
    {
        private Dictionary<int, Point> _snakeParts = new Dictionary<int, Point>();
        private int _snakeLenght = 3;
        private readonly Size MapSize = new Size(16, 16);
        private Point _foodPosition = new Point(0, 0);
        private Stream _iconStream;
        private GlobalKeyboardHook _keyboardHook = new GlobalKeyboardHook();
        private System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer();
        private int _directionX = 0;
        private int _directionY = -1;
        private Random _random = new Random();

        public Form1()
        {
            InitializeComponent();
            _snakeParts = new Dictionary<int, Point>
            {
                { 0, new Point(5, 5) },
                { 1, new Point(5, 6) },
                { 2, new Point(5, 7) }
            };
            _iconStream = Stream.Null;
            _keyboardHook.KeyPressed += KeyPressed;
            _foodPosition.X = _random.Next(0, MapSize.Width);
            _foodPosition.Y = _random.Next(0, MapSize.Height);
            _timer.Interval = 400;
            _timer.Tick += GameTick;
            _timer.Start();
        }

        private void GameTick(object sender, EventArgs e)
        {
            void finish()
            {
                _timer.Stop();
                Task.Run(async () =>
                {
                    this.Text = $"游戏结束！得分：{_snakeLenght - 3}";
                    await Task.Delay(2000);
                    Application.Exit();
                });
            }

            this.Icon = DrawIcon();
            _snakeParts[0] = new Point((_snakeParts[0].X + _directionX + MapSize.Width) % MapSize.Width,
                                       (_snakeParts[0].Y + _directionY + MapSize.Height) % MapSize.Height);
            for (var i = _snakeParts.Count - 1; i > 0; i--)
            {
                _snakeParts[i] = _snakeParts[i - 1];
                _snakeParts[i] = new Point((_snakeParts[i].X + MapSize.Width) % MapSize.Width,
                                       (_snakeParts[i].Y + MapSize.Height) % MapSize.Height);
            }
            foreach (var part in _snakeParts.Skip(1))
            {
                foreach (var otherPart in _snakeParts.Skip(1))
                {
                    if (part.Key != otherPart.Key && part.Value.X == otherPart.Value.X && part.Value.Y == otherPart.Value.Y)
                    {
                        finish();
                        return;
                    }
                }
            }
            if ((_snakeParts[0].X == _foodPosition.X) && (_snakeParts[0].Y == _foodPosition.Y))
            {
                _snakeParts[_snakeParts.Count] = new Point(-1, -1);
                _snakeLenght++;
                this.Text = $"得分：{_snakeLenght - 3}";
                do
                {
                    _foodPosition.X = _random.Next(0, MapSize.Width);
                    _foodPosition.Y = _random.Next(0, MapSize.Height);
                } while (_snakeParts.Values.Any(p => p.X == _foodPosition.X && p.Y == _foodPosition.Y));
            }
        }

        private void KeyPressed(object sender, KeyPressedEventArgs e)
        {
            if (e.Key == Keys.Escape)
            {
                _timer.Stop();
                _keyboardHook.KeyPressed -= KeyPressed;
                Task.Run(async () =>
                {
                    this.Text = "游戏已退出";
                    await Task.Delay(1000);
                    Application.Exit();
                });
            }
            if (e.Key == Keys.W)
            {
                if (_directionY != 1 && _directionY != -1)
                {
                    _directionX = 0;
                    _directionY = -1;
                }
            }
            if (e.Key == Keys.A)
            {
                if (_directionX != 1 && _directionX != -1)
                {
                    _directionX = -1;
                    _directionY = 0;
                }
            }
            if (e.Key == Keys.S)
            {
                if (_directionY != -1 && _directionY != 1)
                {
                    _directionX = 0;
                    _directionY = 1;
                }
            }
            if (e.Key == Keys.D)
            {
                if (_directionX != -1 && _directionX != 1)
                {
                    _directionX = 1;
                    _directionY = 0;
                }
            }
        }

        private Icon DrawIcon()
        {
            var bitmap = new Bitmap(MapSize.Width, MapSize.Height);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
                g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                g.Clear(Color.Transparent);
                foreach (var part in _snakeParts.Values)
                {
                    g.FillRectangle(Brushes.White, new Rectangle(part.X, part.Y, 1, 1));
                }
                g.FillRectangle(Brushes.Red, new Rectangle(_foodPosition.X, _foodPosition.Y, 1, 1));
            }
            _iconStream = BitmapToIconStream(bitmap);
            return new Icon(_iconStream);
        }

        private static Stream BitmapToIconStream(Bitmap bitmap)
        {
            // 使用Icon.FromHandle方法创建Icon
            IntPtr hIcon = bitmap.GetHicon();
            try
            {
                using (var icon = Icon.FromHandle(hIcon))
                {
                    var stream = new MemoryStream();
                    icon.Save(stream);
                    stream.Position = 0; // 重置流位置
                    return stream;
                }
            }
            finally
            {
                // 清理图标句柄
                DestroyIcon(hIcon);
            }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);
    }
}
