using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace RobloxMultiUtility
{
    public class UiBuilder
    {
        private readonly ResourceDictionary _resources;

        public UiBuilder(ResourceDictionary resources)
        {
            _resources = resources;
        }

        public System.Windows.Shapes.Path CreateVectorIcon(string pathData, double size = 11)
        {
            var path = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(pathData),
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform,
                StrokeThickness = 1.6,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            path.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "TextBrush");
            return path;
        }


        public Style CreateButtonStyle()
        {
            Style style = new Style(typeof(Button));
            style.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(Color.FromRgb(10, 10, 13))));
            style.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("TextBrush")));
            style.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("AccentBrush")));
            style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1.2)));
            style.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.SemiBold));
            style.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.Hand));

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.Name = "border";
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            border.SetValue(Border.PaddingProperty, new Thickness(8, 5, 8, 5));

            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(presenter);

            template.VisualTree = border;

            Trigger hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(30, 30, 38)), "border"));
            template.Triggers.Add(hoverTrigger);

            Trigger pressTrigger = new Trigger { Property = System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty, Value = true };
            pressTrigger.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("AccentBrush"), "border"));
            template.Triggers.Add(pressTrigger);

            style.Setters.Add(new Setter(Control.TemplateProperty, template));
            return style;
        }

        public TextBox CreateInput(bool multiLine = false)
        {
            TextBox tb = new TextBox
            {
                FontSize = 13,
                Padding = new Thickness(8, 5, 8, 5),
                BorderThickness = new Thickness(1.2)
            };
            tb.SetResourceReference(Control.BackgroundProperty, "InputBrush");
            tb.SetResourceReference(Control.ForegroundProperty, "TextBrush");
            tb.SetResourceReference(Control.BorderBrushProperty, "AccentBrush");
            tb.SetResourceReference(System.Windows.Controls.Primitives.TextBoxBase.CaretBrushProperty, "TextBrush");

            if (multiLine)
            {
                tb.TextWrapping = TextWrapping.Wrap;
                tb.AcceptsReturn = true;
                tb.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            }
            return tb;
        }

        public TextBlock CreateLabel(string text)
        {
            TextBlock lbl = new TextBlock
            {
                Text = text,
                FontSize = 12,
                Margin = new Thickness(0, 0, 0, 4)
            };
            lbl.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            return lbl;
        }

        public Border CreateCard(UIElement child, Thickness margin, Thickness padding)
        {
            Border card = new Border
            {
                CornerRadius = new CornerRadius(10),
                Margin = margin,
                Padding = padding,
                Child = child
            };
            card.SetResourceReference(Border.BackgroundProperty, "CardBrush");
            return card;
        }

        public Border CreatePlaceCard(string title, string subtitle, string imageResourcePath, Color fallbackC1, Color fallbackC2, Action onClick, out TextBlock subtitleBlock)
        {
            Border card = new Border
            {
                CornerRadius = new CornerRadius(12),
                BorderThickness = new Thickness(1.5),
                Margin = new Thickness(8),
                Cursor = Cursors.Hand,
                ClipToBounds = true
            };
            card.SetResourceReference(Border.BackgroundProperty, "CardBrush");
            card.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");

            StackPanel stack = new StackPanel();

            Border banner = new Border
            {
                Height = 130,
                CornerRadius = new CornerRadius(10, 10, 0, 0),
                Background = new LinearGradientBrush(fallbackC1, fallbackC2, 45.0),
                ClipToBounds = true
            };

            try
            {
                System.Windows.Media.Imaging.BitmapImage bmp = new System.Windows.Media.Imaging.BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = new Uri(imageResourcePath, UriKind.RelativeOrAbsolute);
                bmp.EndInit();

                Image img = new Image
                {
                    Source = bmp,
                    Stretch = Stretch.UniformToFill,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                banner.Child = img;
            }
            catch
            {
            }

            StackPanel info = new StackPanel { Margin = new Thickness(12, 10, 12, 12) };
            TextBlock lblTitle = new TextBlock
            {
                Text = title,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                TextWrapping = TextWrapping.Wrap
            };
            lblTitle.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");

            subtitleBlock = new TextBlock
            {
                Text = subtitle,
                FontSize = 11,
                Margin = new Thickness(0, 4, 0, 0),
                TextWrapping = TextWrapping.Wrap
            };
            subtitleBlock.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");

            info.Children.Add(lblTitle);
            info.Children.Add(subtitleBlock);

            stack.Children.Add(banner);
            stack.Children.Add(info);
            card.Child = stack;

            UiAnimator.AttachCardHoverEffect(card);

            card.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                onClick?.Invoke();
            };

            return card;
        }

    }
}
