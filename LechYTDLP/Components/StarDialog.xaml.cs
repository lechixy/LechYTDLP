using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using System;
using System.Numerics;
using Windows.UI.ViewManagement;

namespace LechYTDLP.Components
{
    /// <summary>Says why a star on GitHub helps.</summary>
    public sealed partial class StarDialog : UserControl
    {
        public StarDialog() => InitializeComponent();

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (!new UISettings().AnimationsEnabled) return;

            PopIn(BigStar, 150, -40);
            PopIn(RightStar, 400, 60);
            PopIn(LeftStar, 500, -60);
            PopIn(SmallStar, 600, 60);
        }

        /// <summary>The star grows and turns into place like a spring, once.</summary>
        private static void PopIn(FrameworkElement star, int delay, float angle)
        {
            var visual = ElementCompositionPreview.GetElementVisual(star);
            visual.CenterPoint = new Vector3((float)star.Width / 2, (float)star.Height / 2, 0);

            var scale = visual.Compositor.CreateSpringVector3Animation();
            scale.InitialValue = Vector3.Zero;
            scale.FinalValue = Vector3.One;
            scale.DampingRatio = 0.5f;
            scale.Period = TimeSpan.FromMilliseconds(70);
            scale.DelayTime = TimeSpan.FromMilliseconds(delay);
            scale.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;

            var turn = visual.Compositor.CreateSpringScalarAnimation();
            turn.InitialValue = angle;
            turn.FinalValue = 0;
            turn.DampingRatio = 0.5f;
            turn.Period = TimeSpan.FromMilliseconds(90);
            turn.DelayTime = scale.DelayTime;
            turn.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;

            visual.StartAnimation(nameof(Visual.Scale), scale);
            visual.StartAnimation(nameof(Visual.RotationAngleInDegrees), turn);
        }
    }
}
