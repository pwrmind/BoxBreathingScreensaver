using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace BoxBreathingVoxelScreensaver
{
    public class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            var app = new System.Windows.Application();
            string mode = args.Length > 0 ? args[0].ToLower().Trim() : "/s";

            if (mode.StartsWith("/c"))
            {
                app.Run(new SettingsWindow());
            }
            else if (mode.StartsWith("/p"))
            {
                if (args.Length > 1 && IntPtr.TryParse(args[1], out IntPtr previewHandle))
                {
                    var previewWin = new ScreensaverWindow(true)
                    {
                        Width = 320,
                        Height = 240,
                        WindowStyle = System.Windows.WindowStyle.None,
                        WindowStartupLocation = System.Windows.WindowStartupLocation.Manual,
                        Left = 0,
                        Top = 0
                    };
                    var helper = new System.Windows.Interop.WindowInteropHelper(previewWin);
                    SetParent(helper.Handle, previewHandle);
                    app.Run(previewWin);
                }
            }
            else if (mode.StartsWith("/s"))
            {
                ScreensaverWindow? first = null;
                foreach (var screen in System.Windows.Forms.Screen.AllScreens)
                {
                    var win = new ScreensaverWindow(false)
                    {
                        Left = screen.Bounds.X,
                        Top = screen.Bounds.Y,
                        Width = screen.Bounds.Width,
                        Height = screen.Bounds.Height
                    };
                    win.Show();
                    first ??= win;
                }
                if (first != null)
                    app.Run(first);
            }
        }

        [DllImport("user32.dll")]
        static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);
    }

    public static class AppSettings
    {
        public static int CycleDuration = 4;
        public static string ColorPalette = "Океан";
        public static int TotalCyclesCompleted = 0;

        private static readonly string ConfigPath =
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "bb_vox_settings.txt");

        static AppSettings()
        {
            Load();
        }

        public static void Load()
        {
            if (!System.IO.File.Exists(ConfigPath)) return;
            try
            {
                var lines = System.IO.File.ReadAllLines(ConfigPath);
                if (lines.Length >= 3)
                {
                    if (int.TryParse(lines[0], out int d)) CycleDuration = d;
                    ColorPalette = lines[1] ?? "Океан";
                    if (int.TryParse(lines[2], out int c)) TotalCyclesCompleted = c;
                }
            }
            catch { /* ignore */ }
        }

        public static void Save()
        {
            try
            {
                System.IO.File.WriteAllLines(ConfigPath, new[]
                {
                    CycleDuration.ToString(),
                    ColorPalette,
                    TotalCyclesCompleted.ToString()
                });
            }
            catch { /* ignore */ }
        }
    }

    public class SettingsWindow : System.Windows.Window
    {
        public SettingsWindow()
        {
            Title = "Настройки КПТ-Воксель Заставки";
            Width = 400; Height = 250;
            WindowStartupLocation = System.Windows.WindowStartupLocation.CenterScreen;
            Background = System.Windows.Media.Brushes.WhiteSmoke;

            var grid = new System.Windows.Controls.Grid { Margin = new System.Windows.Thickness(20) };
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = System.Windows.GridLength.Auto });
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = System.Windows.GridLength.Auto });
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = System.Windows.GridLength.Auto });
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = System.Windows.GridLength.Auto });

            var panelDuration = new System.Windows.Controls.StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                Margin = new System.Windows.Thickness(0, 0, 0, 15)
            };
            panelDuration.Children.Add(new System.Windows.Controls.TextBlock
            {
                Text = "Время одной фазы дыхания (сек): ",
                Width = 220,
                VerticalAlignment = System.Windows.VerticalAlignment.Center
            });
            var comboDuration = new System.Windows.Controls.ComboBox { Width = 80 };
            comboDuration.Items.Add(4); comboDuration.Items.Add(5); comboDuration.Items.Add(6);
            comboDuration.SelectedItem = AppSettings.CycleDuration;
            panelDuration.Children.Add(comboDuration);
            System.Windows.Controls.Grid.SetRow(panelDuration, 0);
            grid.Children.Add(panelDuration);

            var panelPalette = new System.Windows.Controls.StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                Margin = new System.Windows.Thickness(0, 0, 0, 15)
            };
            panelPalette.Children.Add(new System.Windows.Controls.TextBlock
            {
                Text = "Воксельная 3D палитра: ",
                Width = 220,
                VerticalAlignment = System.Windows.VerticalAlignment.Center
            });
            var comboPalette = new System.Windows.Controls.ComboBox { Width = 100 };
            comboPalette.Items.Add("Океан"); comboPalette.Items.Add("Закат"); comboPalette.Items.Add("Монохром");
            comboPalette.SelectedItem = AppSettings.ColorPalette;
            panelPalette.Children.Add(comboPalette);
            System.Windows.Controls.Grid.SetRow(panelPalette, 1);
            grid.Children.Add(panelPalette);

            var textStats = new System.Windows.Controls.TextBlock
            {
                Text = $"Завершено КПТ-циклов за всё время: {AppSettings.TotalCyclesCompleted}",
                FontWeight = System.Windows.FontWeights.Bold,
                Margin = new System.Windows.Thickness(0, 0, 0, 20)
            };
            System.Windows.Controls.Grid.SetRow(textStats, 2);
            grid.Children.Add(textStats);

            var btnSave = new System.Windows.Controls.Button
            {
                Content = "Сохранить",
                Width = 120,
                Height = 30,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center
            };
            btnSave.Click += (_, _) =>
            {
                if (comboDuration.SelectedItem != null)
                    AppSettings.CycleDuration = (int)comboDuration.SelectedItem;
                if (comboPalette.SelectedItem != null)
                    AppSettings.ColorPalette = comboPalette.SelectedItem.ToString()!;
                AppSettings.Save();
                Close();
            };
            System.Windows.Controls.Grid.SetRow(btnSave, 3);
            grid.Children.Add(btnSave);

            Content = grid;
        }
    }

    public class VoxelParticle
    {
        public System.Windows.Media.Media3D.GeometryModel3D Model { get; set; } = default!;
        public System.Windows.Media.Media3D.Vector3D BaseVelocity { get; set; }
        public System.Windows.Media.Media3D.Point3D CurrentPosition { get; set; }
        public double AngleOffset { get; set; }
    }

    public class ScreensaverWindow : System.Windows.Window
    {
        private readonly bool _isPreview;
        private System.Windows.Point _mousePos;
        private System.Windows.Controls.Viewport3D _viewport = new();
        private System.Windows.Media.Media3D.Model3DGroup _modelGroup = new();
        private readonly List<VoxelParticle> _voxels = new();
        private System.Windows.Threading.DispatcherTimer _loopTimer = new();
        private int _currentPhase;
        private double _phaseProgress;
        private int _sessionCyclesCompleted;
        private System.Windows.Controls.TextBlock _textInstruction = new();
        private System.Windows.Controls.TextBlock _textCounter = new();

        public ScreensaverWindow(bool previewMode)
        {
            _isPreview = previewMode;
            WindowStyle = System.Windows.WindowStyle.None;
            ResizeMode = System.Windows.ResizeMode.NoResize;
            Background = System.Windows.Media.Brushes.Black;

            if (!_isPreview)
            {
                WindowState = System.Windows.WindowState.Maximized;
                Topmost = true;
                Cursor = System.Windows.Input.Cursors.None;
                ShowInTaskbar = false;
            }

            InitUI();
            Init3D();
            CreateVoxelRibbons();

            _loopTimer.Interval = TimeSpan.FromMilliseconds(16);
            _loopTimer.Tick += OnAnimationTick;
            _loopTimer.Start();

            if (!_isPreview)
            {
                MouseMove += OnWindowMouseMove;
                KeyDown += OnWindowKeyDown;
                MouseDown += OnWindowMouseDown;
            }
        }

        private void InitUI()
        {
            var grid = new System.Windows.Controls.Grid();

            _viewport = new System.Windows.Controls.Viewport3D();
            grid.Children.Add(_viewport);

            _textInstruction = new System.Windows.Controls.TextBlock
            {
                Text = "Вдох",
                Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(200, 255, 255, 255)),
                FontSize = _isPreview ? 14 : 36,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI Light"),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = System.Windows.VerticalAlignment.Center,
                Margin = new System.Windows.Thickness(0, 0, 0, _isPreview ? 20 : 100)
            };
            grid.Children.Add(_textInstruction);

            _textCounter = new System.Windows.Controls.TextBlock
            {
                Text = $"Циклы: 0 (Всего: {AppSettings.TotalCyclesCompleted})",
                Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(120, 255, 255, 255)),
                FontSize = _isPreview ? 10 : 18,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                VerticalAlignment = System.Windows.VerticalAlignment.Bottom,
                Margin = new System.Windows.Thickness(20)
            };
            grid.Children.Add(_textCounter);

            Content = grid;
        }

        private void Init3D()
        {
            var camera = new System.Windows.Media.Media3D.PerspectiveCamera
            {
                Position = new System.Windows.Media.Media3D.Point3D(0, 0, 40),
                LookDirection = new System.Windows.Media.Media3D.Vector3D(0, 0, -1),
                UpDirection = new System.Windows.Media.Media3D.Vector3D(0, 1, 0),
                FieldOfView = 60
            };
            _viewport.Camera = camera;

            _modelGroup = new System.Windows.Media.Media3D.Model3DGroup();
            _modelGroup.Children.Add(new System.Windows.Media.Media3D.AmbientLight(System.Windows.Media.Color.FromRgb(40, 40, 40)));
            _modelGroup.Children.Add(new System.Windows.Media.Media3D.DirectionalLight(System.Windows.Media.Colors.White,
                new System.Windows.Media.Media3D.Vector3D(-1, -1, -1)));

            var visual = new System.Windows.Media.Media3D.ModelVisual3D { Content = _modelGroup };
            _viewport.Children.Add(visual);
        }

        private void CreateVoxelRibbons()
        {
            const int ribbonCount = 6;
            const int voxelsPerRibbon = 40;
            var rand = new Random();
            var cubeMesh = CreateCubeMesh();

            for (int r = 0; r < ribbonCount; r++)
            {
                for (int v = 0; v < voxelsPerRibbon; v++)
                {
                    var model = new System.Windows.Media.Media3D.GeometryModel3D
                    {
                        Geometry = cubeMesh,
                        Material = new System.Windows.Media.Media3D.DiffuseMaterial(GetPaletteColor(0))
                    };

                    double angle = v * 0.15 + r * (Math.PI * 2 / ribbonCount);
                    double radius = 10 + v * 0.3;
                    double x = Math.Cos(angle) * radius;
                    double y = Math.Sin(angle) * radius;
                    double z = -v * 0.5;

                    var particle = new VoxelParticle
                    {
                        Model = model,
                        CurrentPosition = new System.Windows.Media.Media3D.Point3D(x, y, z),
                        BaseVelocity = new System.Windows.Media.Media3D.Vector3D(x / radius, y / radius, 0.2),
                        AngleOffset = angle
                    };

                    var transGroup = new System.Windows.Media.Media3D.Transform3DGroup();
                    transGroup.Children.Add(new System.Windows.Media.Media3D.TranslateTransform3D(x, y, z));
                    model.Transform = transGroup;
                    _modelGroup.Children.Add(model);
                    _voxels.Add(particle);
                }
            }
        }

        private static System.Windows.Media.Media3D.MeshGeometry3D CreateCubeMesh()
        {
            var mesh = new System.Windows.Media.Media3D.MeshGeometry3D();
            double s = 0.3;
            System.Windows.Media.Media3D.Point3D[] positions =
            {
                new(-s, -s, s), new(s, -s, s), new(s, s, s), new(-s, s, s),
                new(-s, -s, -s), new(s, -s, -s), new(s, s, -s), new(-s, s, -s)
            };
            foreach (var p in positions) mesh.Positions.Add(p);
            int[] indices =
            {
                0,1,2, 0,2,3, 1,5,6, 1,6,2, 5,4,7, 5,7,6,
                4,0,3, 4,3,7, 3,2,6, 3,6,7, 4,5,1, 4,1,0
            };
            foreach (var i in indices) mesh.TriangleIndices.Add(i);
            return mesh;
        }

        private void OnAnimationTick(object? sender, EventArgs e)
        {
            double step = 0.016 / AppSettings.CycleDuration;
            _phaseProgress += step;
            if (_phaseProgress >= 1.0)
            {
                _phaseProgress = 0;
                _currentPhase = (_currentPhase + 1) % 4;
                if (_currentPhase == 0)
                {
                    _sessionCyclesCompleted++;
                    AppSettings.TotalCyclesCompleted++;
                    if (AppSettings.TotalCyclesCompleted % 10 == 0)
                        AppSettings.Save();
                    _textCounter.Text = $"Циклы: {_sessionCyclesCompleted} (Всего: {AppSettings.TotalCyclesCompleted})";
                }
            }

            UpdateUIInstructions();
            UpdateVoxelPhysics();
        }

        private void UpdateUIInstructions()
        {
            int sec = (int)Math.Ceiling((1.0 - _phaseProgress) * AppSettings.CycleDuration);
            _textInstruction.Text = _currentPhase switch
            {
                0 => $"Вдох\n {sec}",
                1 => $"Задержка\n {sec}",
                2 => $"Выдох\n {sec}",
                _ => $"Задержка\n {sec}"
            };
        }

        private void UpdateVoxelPhysics()
        {
            double time = DateTime.Now.TimeOfDay.TotalSeconds;
            double breathingScale = _currentPhase switch
            {
                0 => 1.5 - _phaseProgress * 0.8,
                1 => 0.7 + Math.Sin(time * 10) * 0.03,
                2 => 0.7 + _phaseProgress * 1.2,
                _ => 1.9 + Math.Cos(time * 2) * 0.01
            };

            System.Windows.Media.Brush currentBrush = GetPaletteColor(_phaseProgress);
            foreach (var voxel in _voxels)
            {
                ((System.Windows.Media.Media3D.DiffuseMaterial)voxel.Model.Material).Brush = currentBrush;

                double wave = Math.Sin(time + voxel.CurrentPosition.Z * 0.2 + voxel.AngleOffset);
                double tX = Math.Cos(voxel.AngleOffset) * (8 * breathingScale) + wave * 0.5;
                double tY = Math.Sin(voxel.AngleOffset) * (8 * breathingScale) + Math.Cos(time) * 0.5;
                double tZ = voxel.CurrentPosition.Z + voxel.BaseVelocity.Z;
                if (tZ > 10) tZ = -20;
                voxel.CurrentPosition = new System.Windows.Media.Media3D.Point3D(tX, tY, tZ);

                var transGroup = new System.Windows.Media.Media3D.Transform3DGroup();
                transGroup.Children.Add(new System.Windows.Media.Media3D.RotateTransform3D(
                    new System.Windows.Media.Media3D.AxisAngleRotation3D(new System.Windows.Media.Media3D.Vector3D(1, 1, 0),
                        time * 30 + voxel.AngleOffset)));
                transGroup.Children.Add(new System.Windows.Media.Media3D.TranslateTransform3D(tX, tY, tZ));
                voxel.Model.Transform = transGroup;
            }
        }

        private System.Windows.Media.Brush GetPaletteColor(double progress)
        {
            System.Windows.Media.Color c1, c2;
            switch (AppSettings.ColorPalette)
            {
                case "Закат":
                    c1 = System.Windows.Media.Color.FromRgb(138, 43, 226);
                    c2 = System.Windows.Media.Color.FromRgb(255, 99, 71);
                    break;
                case "Монохром":
                    c1 = System.Windows.Media.Color.FromRgb(40, 40, 40);
                    c2 = System.Windows.Media.Color.FromRgb(180, 180, 180);
                    break;
                default: // Океан
                    c1 = System.Windows.Media.Color.FromRgb(0, 50, 150);
                    c2 = System.Windows.Media.Color.FromRgb(64, 224, 208);
                    break;
            }

            double blend = (Math.Sin(DateTime.Now.TimeOfDay.TotalSeconds + progress) + 1) / 2;
            return new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(
                (byte)(c1.R + (c2.R - c1.R) * blend),
                (byte)(c1.G + (c2.G - c1.G) * blend),
                (byte)(c1.B + (c2.B - c1.B) * blend)));
        }

        private void OnWindowMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            System.Windows.Point pos = e.GetPosition(this);
            if (_mousePos.X == 0 && _mousePos.Y == 0)
            {
                _mousePos = pos;
                return;
            }
            if (Math.Abs(_mousePos.X - pos.X) > 5 || Math.Abs(_mousePos.Y - pos.Y) > 5)
                ExitScreensaver();
        }

        private void OnWindowMouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e) => ExitScreensaver();
        private void OnWindowKeyDown(object sender, System.Windows.Input.KeyEventArgs e) => ExitScreensaver();

        private void ExitScreensaver()
        {
            _loopTimer.Stop();
            AppSettings.Save();
            System.Windows.Application.Current.Shutdown();
        }
    }
}