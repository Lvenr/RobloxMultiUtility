using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace RobloxMultiUtility
{
    public class CalibrationOverlayWindow : Window
    {
        private readonly Action<int[], int> _onSaved;
        private readonly Color _accentColor;
        private readonly int _lang;

        public CalibrationOverlayWindow(int[] currentLaneX, int currentHitY, int offsetY, Color accentColor, int lang, Action<int[], int> onSaved)
        {
            _onSaved = onSaved;
            _accentColor = accentColor;
            _lang = lang;

            Title = "Calibration Overlay";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ResizeMode = ResizeMode.CanResizeWithGrip;
            ShowInTaskbar = false;

            // Снимаем жесткие ограничения, чтобы рамку можно было сжать под любой экран
            MinWidth = 100;
            MinHeight = 95;

            double screenW = SystemParameters.PrimaryScreenWidth;
            double screenH = SystemParameters.PrimaryScreenHeight;

            // Адаптивный размер под разрешение текущего монитора (~28% от ширины экрана)
            double defaultWidth = Math.Clamp(screenW * 0.28, 160, 480);
            Width = defaultWidth;
            Height = 125;

            // Ставим по центру экрана в нижней трети (где обычно находятся кружки D F J K)
            Left = (screenW - Width) / 2.0;
            Top = screenH * 0.65;

            BuildOverlayUi();
        }

        private void BuildOverlayUi()
        {
            SolidColorBrush accentBrush = new SolidColorBrush(_accentColor);
            SolidColorBrush bgTint = new SolidColorBrush(Color.FromArgb(45, _accentColor.R, _accentColor.G, _accentColor.B));

            Border frame = new Border
            {
                BorderBrush = accentBrush,
                BorderThickness = new Thickness(2),
                Background = bgTint,
                CornerRadius = new CornerRadius(8),
                Cursor = Cursors.SizeAll
            };

            frame.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ChangedButton == MouseButton.Left) DragMove();
            };

            Grid outerGrid = new Grid();
            outerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            outerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            outerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });

            // Левая и правая ручки для удобного сужения/расширения рамки мышкой
            Border leftHandle = CreateResizeHandle(true);
            Border rightHandle = CreateResizeHandle(false);
            Grid.SetColumn(leftHandle, 0);
            Grid.SetColumn(rightHandle, 2);
            outerGrid.Children.Add(leftHandle);
            outerGrid.Children.Add(rightHandle);

            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(30) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(28) });

            // Верхняя панель с компактными кнопками
            StackPanel topBar = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0)
            };

            Button btnSave = CreateMiniButton(_lang == 0 ? "✓ ОК" : "✓ Apply", accentBrush);
            btnSave.Click += (s, e) => SaveAndClose();

            Button btnCancel = CreateMiniButton("✕", new SolidColorBrush(Color.FromRgb(40, 40, 48)));
            btnCancel.Margin = new Thickness(6, 0, 0, 0);
            btnCancel.Click += (s, e) => Close();

            topBar.Children.Add(btnSave);
            topBar.Children.Add(btnCancel);
            Grid.SetRow(topBar, 0);
            grid.Children.Add(topBar);

            // Белая линия сканирования
            Border scanLine = new Border
            {
                Height = 2,
                Background = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(scanLine, 1);
            grid.Children.Add(scanLine);

            // 4 дорожки D, F, J, K
            Grid lanesGrid = new Grid();
            string[] keys = new string[] { "D", "F", "J", "K" };
            for (int i = 0; i < 4; i++)
            {
                lanesGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                Border laneCol = new Border
                {
                    BorderBrush = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)),
                    BorderThickness = new Thickness(i == 0 ? 0 : 1, 0, 0, 0)
                };

                Border crosshair = new Border
                {
                    Width = 12,
                    Height = 12,
                    CornerRadius = new CornerRadius(6),
                    BorderBrush = accentBrush,
                    BorderThickness = new Thickness(2),
                    Background = new SolidColorBrush(Color.FromArgb(180, 15, 15, 20)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };

                laneCol.Child = crosshair;
                Grid.SetColumn(laneCol, i);
                lanesGrid.Children.Add(laneCol);

                TextBlock lbl = new TextBlock
                {
                    Text = keys[i],
                    Foreground = Brushes.White,
                    FontWeight = FontWeights.Bold,
                    FontSize = 12,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(lbl, i);
                Grid.SetRow(lbl, 2);
                grid.Children.Add(lbl);
            }

            Grid.SetRow(lanesGrid, 1);
            grid.Children.Add(lanesGrid);

            Grid.SetColumn(grid, 1);
            outerGrid.Children.Add(grid);

            frame.Child = outerGrid;
            Content = frame;

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) SaveAndClose();
                else if (e.Key == Key.Escape) Close();
            };
        }

        private Border CreateResizeHandle(bool isLeft)
        {
            Border handle = new Border
            {
                Background = Brushes.Transparent,
                Cursor = Cursors.SizeWE
            };

            bool isResizing = false;
            Point startMouse = new Point();
            double startLeft = 0;
            double startWidth = 0;

            handle.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                isResizing = true;
                startMouse = PointToScreen(e.GetPosition(this));
                startLeft = Left;
                startWidth = Width;
                handle.CaptureMouse();
            };

            handle.MouseMove += (s, e) =>
            {
                if (!isResizing) return;
                Point currentMouse = PointToScreen(e.GetPosition(this));
                PresentationSource source = PresentationSource.FromVisual(this);
                double dpiX = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
                double deltaX = (currentMouse.X - startMouse.X) / dpiX;

                if (isLeft)
                {
                    double newWidth = Math.Max(MinWidth, startWidth - deltaX);
                    Left = startLeft + (startWidth - newWidth);
                    Width = newWidth;
                }
                else
                {
                    Width = Math.Max(MinWidth, startWidth + deltaX);
                }
            };

            handle.MouseLeftButtonUp += (s, e) =>
            {
                if (isResizing)
                {
                    isResizing = false;
                    handle.ReleaseMouseCapture();
                }
            };

            return handle;
        }

        private Button CreateMiniButton(string text, Brush bg)
        {
            return new Button
            {
                Content = text,
                Background = bg,
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(10, 3, 10, 3),
                FontWeight = FontWeights.Bold,
                FontSize = 11,
                Cursor = Cursors.Hand
            };
        }

        private void SaveAndClose()
        {
            double innerWidth = ActualWidth - 16.0;
            double laneWidth = innerWidth / 4.0;
            double centerLogicalY = 30 + ((ActualHeight - 58) / 2.0);

            int[] newLaneX = new int[4];
            int scanY = 0;

            for (int i = 0; i < 4; i++)
            {
                double centerLogicalX = 8.0 + (laneWidth * i) + (laneWidth / 2.0);
                Point screenPt = PointToScreen(new Point(centerLogicalX, centerLogicalY));
                newLaneX[i] = (int)Math.Round(screenPt.X);
                if (i == 0) scanY = (int)Math.Round(screenPt.Y);
            }

            _onSaved?.Invoke(newLaneX, scanY);
            Close();
        }
    }
}
