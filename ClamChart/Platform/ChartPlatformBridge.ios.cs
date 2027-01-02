namespace ClamChart.Platform;

using CoreFoundation;

using CoreGraphics;

using Foundation;

using UIKit;

internal sealed class ChartPlatformBridge : IChartPlatformBridge
{
    private readonly UIView view;
    private readonly Action cancel;
    private readonly ParentScrollGate gate;
    private readonly PreventionObserver observer;
    private readonly NSObject resignToken;
    private bool disposed;
    private UISelectionFeedbackGenerator? tickGenerator;
    private UIImpactFeedbackGenerator? selectionGenerator;

    public ChartPlatformBridge(UIView view, Action cancel)
    {
        this.view = view;
        this.cancel = cancel;
        var reference = new WeakReference<ChartPlatformBridge>(this);
        gate = new ParentScrollGate();
        observer = new PreventionObserver(gate, () => Cancel(reference));
        resignToken = UIApplication.Notifications.ObserveWillResignActive((_, _) => Cancel(reference));
        DispatchQueue.MainQueue.DispatchAsync(Attach);
    }

    void IChartPlatformBridge.SetParentIntercept(bool allow) => gate.SetParentIntercept(allow);

    void IChartPlatformBridge.PerformHaptic(ChartHaptic haptic)
    {
        if (haptic == ChartHaptic.Tick)
        {
            tickGenerator ??= new UISelectionFeedbackGenerator();
            tickGenerator.SelectionChanged();
        }
        else
        {
            selectionGenerator ??= OperatingSystem.IsIOSVersionAtLeast(17, 5)
                ? UIImpactFeedbackGenerator.GetFeedbackGenerator(UIImpactFeedbackStyle.Light, view)
                : new UIImpactFeedbackGenerator(UIImpactFeedbackStyle.Light);
            selectionGenerator.ImpactOccurred();
        }
    }

    public void Dispose()
    {
        disposed = true;
        resignToken.Dispose();
        view.RemoveGestureRecognizer(observer);
        view.RemoveGestureRecognizer(gate);
        observer.Dispose();
        gate.Dispose();
        tickGenerator?.Dispose();
        selectionGenerator?.Dispose();
    }

    private void Attach()
    {
        if (!disposed)
        {
            view.AddGestureRecognizer(gate);
            view.AddGestureRecognizer(observer);
        }
    }

    private static void Cancel(WeakReference<ChartPlatformBridge> reference)
    {
        if (reference.TryGetTarget(out var bridge))
        {
            bridge.cancel();
        }
    }

    private sealed class ParentScrollGate : UIGestureRecognizer
    {
        private const double MovementThreshold = 9;

        private UITouch? touch;
        private CGPoint origin;
        private bool intercepted;

        public ParentScrollGate()
        {
            CancelsTouchesInView = false;
            DelaysTouchesEnded = false;
        }

        public bool IsBlocking(UIGestureRecognizer recognizer) =>
            intercepted && (State is UIGestureRecognizerState.Began or UIGestureRecognizerState.Changed or UIGestureRecognizerState.Ended) && IsParentPan(recognizer);

        public void SetParentIntercept(bool allow)
        {
            intercepted = !allow;
            if (touch is null)
            {
                return;
            }

            if (allow)
            {
                Complete();
            }
            else if (touch.Phase != UITouchPhase.Began)
            {
                Claim();
            }
        }

        public override bool CanPreventGestureRecognizer(UIGestureRecognizer preventedGestureRecognizer) => intercepted && IsParentPan(preventedGestureRecognizer);

        public override void TouchesBegan(NSSet touches, UIEvent evt)
        {
            base.TouchesBegan(touches, evt);
            if ((touch is null) && (touches.AnyObject is UITouch first))
            {
                touch = first;
                origin = first.LocationInView(null);
            }
        }

        public override void TouchesMoved(NSSet touches, UIEvent evt)
        {
            base.TouchesMoved(touches, evt);
            if ((touch is null) || (State != UIGestureRecognizerState.Possible))
            {
                return;
            }

            var point = touch.LocationInView(null);
            if ((Math.Abs(point.X - origin.X) < MovementThreshold) && (Math.Abs(point.Y - origin.Y) < MovementThreshold))
            {
                return;
            }

            if (intercepted)
            {
                Claim();
            }
            else
            {
                Complete();
            }
        }

        public override void TouchesEnded(NSSet touches, UIEvent evt)
        {
            base.TouchesEnded(touches, evt);
            if ((touch is not null) && touches.Contains(touch))
            {
                Complete();
            }
        }

        public override void TouchesCancelled(NSSet touches, UIEvent evt)
        {
            base.TouchesCancelled(touches, evt);
            Complete();
        }

        public override void Reset()
        {
            base.Reset();
            touch = null;
            intercepted = false;
        }

        private void Claim()
        {
            if (State == UIGestureRecognizerState.Possible)
            {
                State = UIGestureRecognizerState.Began;
            }
        }

        private void Complete()
        {
            if (State == UIGestureRecognizerState.Possible)
            {
                State = UIGestureRecognizerState.Failed;
            }
            else if (State is UIGestureRecognizerState.Began or UIGestureRecognizerState.Changed)
            {
                State = UIGestureRecognizerState.Ended;
            }
        }

        private bool IsParentPan(UIGestureRecognizer recognizer) =>
            (recognizer is UIPanGestureRecognizer and not UIScreenEdgePanGestureRecognizer) &&
            (View is { } target) &&
            (recognizer.View is { } parent) &&
            !ReferenceEquals(parent, target) &&
            target.IsDescendantOfView(parent);
    }

    private sealed class PreventionObserver : UIGestureRecognizer
    {
        private readonly ParentScrollGate gate;
        private readonly Action prevented;

        public PreventionObserver(ParentScrollGate gate, Action prevented)
        {
            this.gate = gate;
            this.prevented = prevented;
            CancelsTouchesInView = false;
            DelaysTouchesEnded = false;
        }

        public override bool CanPreventGestureRecognizer(UIGestureRecognizer preventedGestureRecognizer) => false;

        public override bool CanBePreventedByGestureRecognizer(UIGestureRecognizer preventingGestureRecognizer)
        {
            if (!ReferenceEquals(preventingGestureRecognizer, gate) && !gate.IsBlocking(preventingGestureRecognizer))
            {
                prevented();
            }

            return false;
        }

        public override void TouchesEnded(NSSet touches, UIEvent evt)
        {
            base.TouchesEnded(touches, evt);
            Complete(evt);
        }

        public override void TouchesCancelled(NSSet touches, UIEvent evt)
        {
            base.TouchesCancelled(touches, evt);
            Complete(evt);
        }

        private void Complete(UIEvent evt)
        {
            if ((State == UIGestureRecognizerState.Possible) && (evt.TouchesForGestureRecognizer(this)?.All(static x => x is UITouch { Phase: UITouchPhase.Ended or UITouchPhase.Cancelled }) ?? true))
            {
                State = UIGestureRecognizerState.Failed;
            }
        }
    }
}
