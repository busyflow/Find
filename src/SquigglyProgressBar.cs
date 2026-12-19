using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace FindBrowser
{
    /// <summary>
    /// Renders literally ONE continuous progress line:
    /// - [0 .. progressX] is a smooth animated squiggly wave colored to match the UI appearance.
    /// - It tapers smoothly into (progressX, midY) and connects directly into
    /// - [progressX .. width] as a straight track line.
    /// Attaches to CompositionTarget.Rendering only while actively animating (0% CPU when idle).
    /// </summary>
    public class SquigglyProgressBar : FrameworkElement
    {
        private double _targetProgress;
        private double _displayProgress;
        private double _targetAmp;
        private double _displayAmp;
        private double _phase;
        private double _indetPos;
        private int _indetDir = 1;
        private bool _isActive;
        private bool _isIndeterminate;
        private bool _reduceAnimations;
        private bool _hooked;
        private long _lastTicks;

        private Brush _activeBrush = Brushes.White;
        private Brush _trackBrush = Brushes.Gray;
        private Pen _activePen;
        private Pen _trackPen;

        private const double WavePeriod = 18.0;
        private const double WaveMaxAmp = 3.2;
        private const double StrokeActive = 2.6;
        private const double StrokeTrack = 2.4;

        public SquigglyProgressBar()
        {
            Height = 12.0;
            MinHeight = 12.0;
            IsHitTestVisible = false;
            ClipToBounds = false;
            Loaded += (s, e) => UpdateRenderLoop();
            Unloaded += (s, e) => DetachRenderLoop();
            IsVisibleChanged += (s, e) => UpdateRenderLoop();
            RebuildPens();
        }

        public double Progress
        {
            get { return _targetProgress; }
            set
            {
                double clamped = Math.Max(0.0, Math.Min(1.0, value));
                bool snap = Math.Abs(_targetProgress) < 0.0001 && clamped < 0.0001;
                _targetProgress = clamped;
                if (snap || _reduceAnimations)
                    _displayProgress = clamped;
                UpdateRenderLoop();
                InvalidateVisual();
            }
        }

        public void SetProgressImmediate(double value)
        {
            double clamped = Math.Max(0.0, Math.Min(1.0, value));
            _targetProgress = clamped;
            _displayProgress = clamped;
            InvalidateVisual();
        }

        public bool IsActive
        {
            get { return _isActive; }
            set
            {
                if (_isActive == value) return;
                _isActive = value;
                _targetAmp = value ? 1.0 : 0.0;
                if (_reduceAnimations) _displayAmp = _targetAmp;
                UpdateRenderLoop();
                InvalidateVisual();
            }
        }

        public bool IsIndeterminate
        {
            get { return _isIndeterminate; }
            set
            {
                if (_isIndeterminate == value) return;
                _isIndeterminate = value;
                UpdateRenderLoop();
                InvalidateVisual();
            }
        }

        public bool ReduceAnimations
        {
            get { return _reduceAnimations; }
            set
            {
                _reduceAnimations = value;
                if (value)
                {
                    _displayProgress = _targetProgress;
                    _displayAmp = _targetAmp;
                }
                UpdateRenderLoop();
                InvalidateVisual();
            }
        }

        public Brush ActiveBrush
        {
            get { return _activeBrush; }
            set
            {
                _activeBrush = value ?? Brushes.White;
                RebuildPens();
                InvalidateVisual();
            }
        }

        public Brush TrackBrush
        {
            get { return _trackBrush; }
            set
            {
                _trackBrush = value ?? Brushes.Gray;
                RebuildPens();
                InvalidateVisual();
            }
        }

        private void RebuildPens()
        {
            var ap = new Pen(_activeBrush, StrokeActive)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            if (ap.CanFreeze) ap.Freeze();
            _activePen = ap;

            var tp = new Pen(_trackBrush, StrokeTrack)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            if (tp.CanFreeze) tp.Freeze();
            _trackPen = tp;
        }

        private void UpdateRenderLoop()
        {
            bool needsAnim =
                IsLoaded &&
                IsVisible &&
                (
                    (!_reduceAnimations && _isActive) ||
                    Math.Abs(_displayProgress - _targetProgress) > 0.0008 ||
                    Math.Abs(_displayAmp - _targetAmp) > 0.008
                );

            if (needsAnim && !_hooked)
            {
                _lastTicks = Stopwatch.GetTimestamp();
                CompositionTarget.Rendering += OnCompositionRendering;
                _hooked = true;
            }
            else if (!needsAnim && _hooked)
            {
                DetachRenderLoop();
            }
        }

        private void DetachRenderLoop()
        {
            if (_hooked)
            {
                CompositionTarget.Rendering -= OnCompositionRendering;
                _hooked = false;
            }
        }

        private void OnCompositionRendering(object sender, EventArgs e)
        {
            long now = Stopwatch.GetTimestamp();
            double dt = (now - _lastTicks) / (double)Stopwatch.Frequency;
            _lastTicks = now;
            if (dt <= 0) return;
            if (dt > 0.05) dt = 0.05;

            if (!_reduceAnimations && _isActive)
            {
                // Seamless constant-speed wave cruise (~1.55 cycles/sec)
                _phase -= dt * Math.PI * 2.0 * 1.55;
                if (_phase < -Math.PI * 200.0) _phase += Math.PI * 200.0;

                if (_isIndeterminate)
                {
                    _indetPos += _indetDir * dt * 0.92;
                    if (_indetPos >= 1.0) { _indetPos = 1.0; _indetDir = -1; }
                    else if (_indetPos <= 0.0) { _indetPos = 0.0; _indetDir = 1; }
                }
            }

            // Smooth exponential easing for progress & wave flatten/grow
            double kProg = 1.0 - Math.Exp(-10.5 * dt);
            _displayProgress += (_targetProgress - _displayProgress) * kProg;
            if (Math.Abs(_targetProgress - _displayProgress) <= 0.0008)
                _displayProgress = _targetProgress;

            double kAmp = 1.0 - Math.Exp(-11.0 * dt);
            _displayAmp += (_targetAmp - _displayAmp) * kAmp;
            if (Math.Abs(_targetAmp - _displayAmp) <= 0.008)
                _displayAmp = _targetAmp;

            InvalidateVisual();

            if (!_isActive &&
                Math.Abs(_displayProgress - _targetProgress) <= 0.0008 &&
                Math.Abs(_displayAmp - _targetAmp) <= 0.008)
            {
                DetachRenderLoop();
            }
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth;
            double h = ActualHeight;
            if (w <= 2 || h <= 2) return;

            double midY = h * 0.5;
            double amp = WaveMaxAmp * Math.Max(0.0, Math.Min(1.0, _displayAmp));
            double twoPiOverP = (Math.PI * 2.0) / WavePeriod;

            if (_isIndeterminate && _isActive)
            {
                double segLen = Math.Min(92.0, Math.Max(46.0, w * 0.38));
                double maxStart = Math.Max(0.0, w - segLen);
                // Smooth ease-in-out on indeterminate glide
                double eased = _indetPos * _indetPos * (3.0 - 2.0 * _indetPos);
                double segStart = maxStart * eased;
                double segEnd = segStart + segLen;

                // Left straight segment connects seamlessly into (segStart, midY)
                if (segStart > 0.5)
                    dc.DrawLine(_trackPen, new Point(0, midY), new Point(segStart, midY));

                // Middle wiggly segment tapered to exact midY at BOTH ends
                DrawWaveSegment(dc, segStart, segEnd, midY, amp, twoPiOverP, true, true);

                // Right straight segment continues seamlessly from (segEnd, midY)
                if (segEnd < w - 0.5)
                    dc.DrawLine(_trackPen, new Point(segEnd, midY), new Point(w, midY));
                return;
            }

            double splitX = Math.Max(0.0, Math.Min(w, w * _displayProgress));

            // 1. Straight remaining track starts at the EXACT join point (splitX, midY)
            if (splitX < w - 0.5)
            {
                dc.DrawLine(_trackPen, new Point(splitX, midY), new Point(w, midY));
            }

            // 2. Downloaded wiggly segment from x=0 directly into the EXACT join point (splitX, midY)
            if (splitX > 0.5)
            {
                if (amp < 0.08)
                {
                    dc.DrawLine(_activePen, new Point(0, midY), new Point(splitX, midY));
                }
                else
                {
                    DrawWaveSegment(dc, 0.0, splitX, midY, amp, twoPiOverP, false, true);
                }
            }
        }

        private void DrawWaveSegment(
            DrawingContext dc,
            double startX,
            double endX,
            double midY,
            double amp,
            double twoPiOverP,
            bool taperLeft,
            bool taperRight)
        {
            double len = endX - startX;
            if (len <= 0.5) return;

            double taperLen = Math.Min(12.0, len * (taperLeft && taperRight ? 0.32 : 0.45));
            const double step = 1.5;

            var sg = new StreamGeometry();
            using (var ctx = sg.Open())
            {
                double y0 = taperLeft ? midY : (midY + Math.Sin(startX * twoPiOverP + _phase) * amp);
                ctx.BeginFigure(new Point(startX, y0), false, false);

                var pts = new List<Point>((int)(len / step) + 2);
                for (double x = startX + step; x < endX; x += step)
                {
                    double env = 1.0;
                    if (taperLeft && taperLen > 0.5)
                    {
                        double tl = (x - startX) / taperLen;
                        if (tl < 1.0) env *= tl * tl * (3.0 - 2.0 * tl);
                    }
                    if (taperRight && taperLen > 0.5)
                    {
                        double tr = (endX - x) / taperLen;
                        if (tr < 1.0) env *= tr * tr * (3.0 - 2.0 * tr);
                    }
                    double y = midY + Math.Sin(x * twoPiOverP + _phase) * amp * env;
                    pts.Add(new Point(x, y));
                }

                // End EXACTLY at (endX, midY) so the wave physically connects into the straight line!
                double yEnd = taperRight ? midY : (midY + Math.Sin(endX * twoPiOverP + _phase) * amp);
                pts.Add(new Point(endX, yEnd));
                ctx.PolyLineTo(pts, true, true);
            }
            sg.Freeze();
            dc.DrawGeometry(null, _activePen, sg);
        }
    }
}
