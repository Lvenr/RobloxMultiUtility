using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace RobloxMultiUtility
{
    public static class UiAnimator
    {
        // Более мягкая и бархатная кривая замедления в конце (QuarticEase)
        private static readonly QuarticEase SmoothOut = new QuarticEase { EasingMode = EasingMode.EaseOut };
        private static readonly QuarticEase SmoothInOut = new QuarticEase { EasingMode = EasingMode.EaseInOut };

        /// <summary>
        /// Плавное появление экрана или вкладки со сдвигом снизу вверх
        /// </summary>
        public static void AnimateViewEnter(UIElement element, double offsetY = 12, int durationMs = 280)
        {
            if (element == null) return;

            TranslateTransform trans = new TranslateTransform(0, offsetY);
            element.RenderTransform = trans;
            element.Opacity = 0;

            DoubleAnimation fadeAnim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = SmoothOut
            };

            DoubleAnimation slideAnim = new DoubleAnimation(offsetY, 0, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = SmoothOut
            };

            element.BeginAnimation(UIElement.OpacityProperty, fadeAnim);
            trans.BeginAnimation(TranslateTransform.YProperty, slideAnim);
        }

        /// <summary>
        /// Плавное изменение значения ProgressBar без рывков
        /// </summary>
        public static void AnimateProgress(ProgressBar bar, double targetValue, int durationMs = 550)
        {
            if (bar == null) return;

            DoubleAnimation anim = new DoubleAnimation(targetValue, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = SmoothOut
            };
            bar.BeginAnimation(System.Windows.Controls.Primitives.RangeBase.ValueProperty, anim);
        }

        /// <summary>
        /// Мягкий подъём карточки плейса при наведении курсора
        /// </summary>
        public static void AttachCardHoverEffect(Border card)
        {
            if (card == null) return;

            TranslateTransform trans = new TranslateTransform(0, 0);
            card.RenderTransform = trans;

            card.MouseEnter += (s, e) =>
            {
                DoubleAnimation upAnim = new DoubleAnimation(-4, TimeSpan.FromMilliseconds(220)) { EasingFunction = SmoothOut };
                DoubleAnimation opAnim = new DoubleAnimation(0.92, TimeSpan.FromMilliseconds(220)) { EasingFunction = SmoothOut };
                trans.BeginAnimation(TranslateTransform.YProperty, upAnim);
                card.BeginAnimation(UIElement.OpacityProperty, opAnim);
            };

            card.MouseLeave += (s, e) =>
            {
                DoubleAnimation downAnim = new DoubleAnimation(0, TimeSpan.FromMilliseconds(240)) { EasingFunction = SmoothOut };
                DoubleAnimation opAnim = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(240)) { EasingFunction = SmoothOut };
                trans.BeginAnimation(TranslateTransform.YProperty, downAnim);
                card.BeginAnimation(UIElement.OpacityProperty, opAnim);
            };
        }

        /// <summary>
        /// Бархатное изменение размеров окна (сворачивание в Mini-HUD и разворачивание обратно)
        /// </summary>
        public static void AnimateWindowSize(Window window, double targetWidth, double targetHeight, int durationMs = 340, Action? onCompleted = null)
        {
            if (window == null) return;

            window.BeginAnimation(FrameworkElement.WidthProperty, null);
            window.BeginAnimation(FrameworkElement.HeightProperty, null);

            DoubleAnimation widthAnim = new DoubleAnimation(window.ActualWidth, targetWidth, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = SmoothInOut,
                FillBehavior = FillBehavior.Stop
            };

            DoubleAnimation heightAnim = new DoubleAnimation(window.ActualHeight, targetHeight, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = SmoothInOut,
                FillBehavior = FillBehavior.Stop
            };

            heightAnim.Completed += (s, e) =>
            {
                window.Width = targetWidth;
                window.Height = targetHeight;
                onCompleted?.Invoke();
            };

            window.BeginAnimation(FrameworkElement.WidthProperty, widthAnim);
            window.BeginAnimation(FrameworkElement.HeightProperty, heightAnim);
        }

        /// <summary>
        /// Плавное затухание и сжатие перед сворачиванием в панель задач
        /// </summary>
        public static void AnimateMinimize(Window window, double restoreOpacity)
        {
            if (window == null) return;

            DoubleAnimation fadeOut = new DoubleAnimation(window.Opacity, 0.0, TimeSpan.FromMilliseconds(240))
            {
                EasingFunction = SmoothInOut
            };

            fadeOut.Completed += (s, e) =>
            {
                window.WindowState = WindowState.Minimized;
                window.BeginAnimation(UIElement.OpacityProperty, null);
                window.Opacity = restoreOpacity;
            };

            window.BeginAnimation(UIElement.OpacityProperty, fadeOut);
        }
    }
}
