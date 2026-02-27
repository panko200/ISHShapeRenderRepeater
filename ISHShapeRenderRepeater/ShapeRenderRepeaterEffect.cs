using SkiaSharp;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Numerics;
using System.Windows.Media;
using Iyahon_ShapeCore;
using Vortice.DCommon;
using Vortice.Direct2D1;
using Vortice.Direct2D1.Effects;
using Vortice.DXGI;
using Vortice.Mathematics;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Exo;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin.Effects;

namespace ISHShapeRenderRepeater
{
    public enum LayoutOrientation { Row, Column }
    public enum OrderMode { Standard, Mirror, Random }
    public enum OffsetMode { Directional, Angular }

    [VideoEffect("ISH 3. 描画: リピーター", ["シェイプISH"], ["Repeater", "Clone", "Render"])]
    internal class ShapeRenderRepeaterEffect : VideoEffectBase
    {
        public override string Label => "ISH 3. 描画: リピーター"; 
        
        [Display(GroupName = "レイアウト", Name = "ミラーコピー")]
        [ToggleSlider]
        public bool MirrorCopies { get => _mirrorCopies; set => Set(ref _mirrorCopies, value); }
        private bool _mirrorCopies = false; 
        
        [Display(GroupName = "レイアウト", Name = "X方向反転")]
        [ToggleSlider]
        public bool ReverseDirectionX { get => _reverseDirectionX; set => Set(ref _reverseDirectionX, value); }
        private bool _reverseDirectionX = false; 
        
        [Display(GroupName = "レイアウト", Name = "Y方向反転")]
        [ToggleSlider]
        public bool ReverseDirectionY { get => _reverseDirectionY; set => Set(ref _reverseDirectionY, value); }
        private bool _reverseDirectionY = false;

        [Display(GroupName = "レイアウト", Name = "コピー数 X")]
        [AnimationSlider("F0", "個", 1, 50)]
        public Animation CopiesX { get; } = new Animation(3, 1, 100); 
        
        [Display(GroupName = "レイアウト", Name = "コピー数 Y")]
        [AnimationSlider("F0", "個", 1, 50)]
        public Animation CopiesY { get; } = new Animation(1, 1, 100); 
        
        [Display(GroupName = "レイアウト", Name = "間隔 X")]
        [AnimationSlider("F1", "px", -500.0f, 500.0f)]
        public Animation PaddingX { get; } = new Animation(100.0f, -100000.0f, 100000.0f); 
        
        [Display(GroupName = "レイアウト", Name = "間隔 Y")]
        [AnimationSlider("F1", "px", -500.0f, 500.0f)]
        public Animation PaddingY { get; } = new Animation(100.0f, -100000.0f, 100000.0f); 
        
        [Display(GroupName = "行/列のズレ", Name = "モード")]
        [EnumComboBox]
        public OffsetMode OffsetMode { get => _offsetMode; set => Set(ref _offsetMode, value); }
        private OffsetMode _offsetMode = OffsetMode.Directional; 
        
        [Display(GroupName = "行/列のズレ", Name = "行ズレ / 距離")]
        [AnimationSlider("F1", "", -500.0f, 500.0f)]
        public Animation OffsetParam1 { get; } = new Animation(0.0f, -10000.0f, 10000.0f); 
        
        [Display(GroupName = "行/列のズレ", Name = "列ズレ / 角度")]
        [AnimationSlider("F1", "", -500.0f, 500.0f)]
        public Animation OffsetParam2 { get; } = new Animation(0.0f, -10000.0f, 10000.0f); 
        
        [Display(GroupName = "トランスフォーム", Name = "回転ステップ")]
        [AnimationSlider("F1", "°", -180.0f, 180.0f)]
        public Animation StepRotate { get; } = new Animation(0.0f, -36000.0f, 36000.0f); 
        
        [Display(GroupName = "トランスフォーム", Name = "スケールステップ")]
        [AnimationSlider("F1", "%", 10.0f, 200.0f)]
        public Animation StepScale { get; } = new Animation(100.0f, 0.0f, 300.0f);

        [Display(GroupName = "時間制御", Name = "順番に出現させる")]
        [ToggleSlider]
        public bool SequentialShow { get => _sequentialShow; set => Set(ref _sequentialShow, value); }
        private bool _sequentialShow = false; 
        
        [Display(GroupName = "時間制御", Name = "出現間隔 (秒)")]
        [AnimationSlider("F2", "秒", 0.01f, 2.0f)]
        public Animation IntervalSeconds { get; } = new Animation(0.1f, 0.01f, 10.0f);

        [Display(GroupName = "順番制御", Name = "優先方向")]
        [EnumComboBox]
        public LayoutOrientation Orientation { get => _orientation; set => Set(ref _orientation, value); }
        private LayoutOrientation _orientation = LayoutOrientation.Row; 
        
        [Display(GroupName = "順番制御", Name = "並び順")]
        [EnumComboBox]
        public OrderMode Order { get => _order; set => Set(ref _order, value); }
        private OrderMode _order = OrderMode.Standard; 
        
        [Display(GroupName = "順番制御", Name = "ランダムシード")]
        [AnimationSlider("F0", "", 0, 100)]
        public Animation RandomSeed { get; } = new Animation(0, 0, 1000); 
        
        [Display(GroupName = "順番制御", Name = "順序を反転")]
        [ToggleSlider]
        public bool ReverseOrder { get => _reverseOrder; set => Set(ref _reverseOrder, value); }
        private bool _reverseOrder = false; 
        
        [Display(GroupName = "順番制御", Name = "順序を可視化(虹色)")]
        [ToggleSlider]
        public bool VisualizerOrder { get => _visualizerOrder; set => Set(ref _visualizerOrder, value); }
        private bool _visualizerOrder = false;

        [Display(GroupName = "ブレンディング", Name = "開始の明るさ")]
        [AnimationSlider("F1", "%", 0.0f, 200.0f)]
        public Animation StartBrightness { get; } = new Animation(100.0f, 0.0f, 500.0f); 
        
        [Display(GroupName = "ブレンディング", Name = "終了の明るさ")]
        [AnimationSlider("F1", "%", 0.0f, 200.0f)]
        public Animation EndBrightness { get; } = new Animation(100.0f, 0.0f, 500.0f); 
        
        [Display(GroupName = "ブレンディング", Name = "終了不透明度")]
        [AnimationSlider("F1", "%", 0.0f, 100.0f)]
        public Animation EndOpacity { get; } = new Animation(100.0f, 0.0f, 100.0f); 
        
        [Display(GroupName = "描画設定", Name = "描画スタイル")]
        [EnumComboBox]
        public PaintStyleMode PaintStyle { get => _paintStyle; set => Set(ref _paintStyle, value); }
        private PaintStyleMode _paintStyle = PaintStyleMode.Fill; 
        
        [Display(GroupName = "描画設定", Name = "線の太さ")]
        [AnimationSlider("F1", "px", 1.0f, 100.0f)]
        public Animation StrokeWidth { get; } = new Animation(5.0f, 1.0f, 500.0f); 
        
        [Display(GroupName = "描画設定", Name = "色")]
        [ColorPicker]
        public System.Windows.Media.Color FillColor { get => _fillColor; set => Set(ref _fillColor, value); }
        private System.Windows.Media.Color _fillColor = System.Windows.Media.Colors.White;

        public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription exoOutputDescription) => [];
        public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices) => new ShapeRenderRepeaterProcessor(devices, this);
        protected override IEnumerable<IAnimatable> GetAnimatables() => [CopiesX, CopiesY, PaddingX, PaddingY, OffsetParam1, OffsetParam2, StepRotate, StepScale, IntervalSeconds, StartBrightness, EndBrightness, EndOpacity, RandomSeed, StrokeWidth];
    }

    internal class ShapeRenderRepeaterProcessor : IVideoEffectProcessor
    {
        private readonly IGraphicsDevicesAndContext _devices;
        private readonly ShapeRenderRepeaterEffect _item;
        private ID2D1Image? _input;
        private AffineTransform2D? _mapTransformEffect;
        private ID2D1Bitmap? _outD2DBitmap;
        private ID2D1Image? _transformOutput;
        private bool _isEffectReady = false;

        public ShapeRenderRepeaterProcessor(IGraphicsDevicesAndContext devices, ShapeRenderRepeaterEffect item)
        {
            _devices = devices; _item = item;
            _mapTransformEffect = new AffineTransform2D(_devices.DeviceContext);
            _transformOutput = _mapTransformEffect.Output;
        }

        public ID2D1Image Output => (_isEffectReady && _transformOutput != null) ? _transformOutput : (_input ?? throw new NullReferenceException());
        public void SetInput(ID2D1Image? input) { _input = input; }

        public DrawDescription Update(EffectDescription desc)
        {
            _isEffectReady = false;
            if (_input == null) return desc.DrawDescription;

            var dc = _devices.DeviceContext;
            var frame = desc.ItemPosition.Frame;
            var len = desc.ItemDuration.Frame;
            var fps = desc.FPS;
            var layer = desc.Layer;

            using var path = ShapeManager.GetPath(layer, frame);
            if (path == null) return desc.DrawDescription;

            Vortice.RawRectF rawBounds;
            try { rawBounds = dc.GetImageLocalBounds(_input); } catch { return desc.DrawDescription; }
            int left = (int)Math.Floor(rawBounds.Left);
            int top = (int)Math.Floor(rawBounds.Top);
            int width = (int)Math.Ceiling(rawBounds.Right) - left;
            int height = (int)Math.Ceiling(rawBounds.Bottom) - top;

            // パラメータ取得
            int countX = Math.Max(1, (int)_item.CopiesX.GetValue(frame, len, fps));
            int countY = Math.Max(1, (int)_item.CopiesY.GetValue(frame, len, fps));
            float padX = (float)_item.PaddingX.GetValue(frame, len, fps);
            float padY = (float)_item.PaddingY.GetValue(frame, len, fps);
            bool mirrorCopies = _item.MirrorCopies;
            bool revX = _item.ReverseDirectionX;
            bool revY = _item.ReverseDirectionY;

            OffsetMode offsetMode = _item.OffsetMode;
            float param1 = (float)_item.OffsetParam1.GetValue(frame, len, fps);
            float param2 = (float)_item.OffsetParam2.GetValue(frame, len, fps);
            float rowOffX = 0f; float colOffY = 0f;
            if (offsetMode == OffsetMode.Directional) { rowOffX = param1; colOffY = param2; }
            else { float angleRad = param2 * MathF.PI / 180f; rowOffX = MathF.Cos(angleRad) * param1; colOffY = MathF.Sin(angleRad) * param1; }

            float stepRotate = (float)_item.StepRotate.GetValue(frame, len, fps);
            float stepScale = (float)_item.StepScale.GetValue(frame, len, fps) / 100f;
            bool sequentialShow = _item.SequentialShow;
            float intervalSeconds = (float)_item.IntervalSeconds.GetValue(frame, len, fps);

            float startBrightness = (float)_item.StartBrightness.GetValue(frame, len, fps) / 100f;
            float endBrightness = (float)_item.EndBrightness.GetValue(frame, len, fps) / 100f;
            float endOpacity = (float)_item.EndOpacity.GetValue(frame, len, fps) / 100f;

            LayoutOrientation orientation = _item.Orientation;
            OrderMode orderMode = _item.Order;
            int randomSeed = (int)_item.RandomSeed.GetValue(frame, len, fps);
            bool reverseOrder = _item.ReverseOrder;
            bool visualizer = _item.VisualizerOrder;

            PaintStyleMode paintStyle = _item.PaintStyle;
            float strokeWidth = (float)_item.StrokeWidth.GetValue(frame, len, fps);
            var c = _item.FillColor;
            SKColor solidColor = new SKColor(c.R, c.G, c.B, c.A);

            int actualCountX = mirrorCopies ? (countX * 2 - 1) : countX;
            int actualCountY = mirrorCopies ? (countY * 2 - 1) : countY;

            // キャンバスサイズを計算（パスのサイズに合わせて広げる）
            var pB = path.Bounds;
            float pW = pB.Right - pB.Left;
            float pH = pB.Bottom - pB.Top;
            int maxOutW = (int)Math.Ceiling(pW * actualCountX + Math.Abs(padX * actualCountX) + Math.Abs(rowOffX * actualCountY) + 1000);
            int maxOutH = (int)Math.Ceiling(pH * actualCountY + Math.Abs(padY * actualCountY) + Math.Abs(colOffY * actualCountX) + 1000);
            maxOutW = Math.Min(maxOutW, 8000); maxOutH = Math.Min(maxOutH, 8000);

            using var outBitmap = new SKBitmap(maxOutW, maxOutH, SKColorType.Bgra8888, SKAlphaType.Premul);
            using var canvas = new SKCanvas(outBitmap);
            canvas.Clear(SKColors.Transparent);

            // パスを中心に寄せるためのオフセット
            float drawOffsetX = (maxOutW / 2f) - pB.MidX;
            float drawOffsetY = (maxOutH / 2f) - pB.MidY;

            // パス自体をキャンバスの中央に移動
            using var centeredPath = new SKPath();
            path.Transform(SKMatrix.CreateTranslation(drawOffsetX, drawOffsetY), centeredPath);

            using var drawPaint = new SKPaint { IsAntialias = true, StrokeJoin = SKStrokeJoin.Round, StrokeCap = SKStrokeCap.Round };
            if (paintStyle == PaintStyleMode.Stroke) { drawPaint.Style = SKPaintStyle.Stroke; drawPaint.StrokeWidth = strokeWidth; }
            else drawPaint.Style = SKPaintStyle.Fill;

            int totalCopies = actualCountX * actualCountY;
            float[] indices = new float[totalCopies];

            if (orderMode == OrderMode.Random)
            {
                List<int> list = new List<int>(); for (int i = 0; i < totalCopies; i++) list.Add(i);
                Random rnd = new Random(randomSeed);
                for (int i = 0; i < totalCopies; i++) { int swapIdx = rnd.Next(i, totalCopies); int temp = list[i]; list[i] = list[swapIdx]; list[swapIdx] = temp; }
                for (int i = 0; i < totalCopies; i++) indices[i] = list[i];
            }
            else
            {
                for (int cy = 0; cy < actualCountY; cy++)
                {
                    for (int cx = 0; cx < actualCountX; cx++)
                    {
                        int logicalIndex = (orientation == LayoutOrientation.Column) ? (cx * actualCountY + cy) : (cy * actualCountX + cx);
                        float t = logicalIndex;
                        if (orderMode == OrderMode.Mirror) t = Math.Abs(logicalIndex - (totalCopies - 1) / 2.0f);
                        indices[cy * actualCountX + cx] = t;
                    }
                }
            }

            if (reverseOrder)
            {
                float maxVal = 0;
                for (int i = 0; i < totalCopies; i++) if (indices[i] > maxVal) maxVal = indices[i];
                for (int i = 0; i < totalCopies; i++) indices[i] = maxVal - indices[i];
            }

            SKPoint center = new SKPoint(maxOutW / 2f, maxOutH / 2f);
            float effectivePadX = revX ? -padX : padX;
            float effectivePadY = revY ? -padY : padY;

            float layoutStartX = 0; float layoutStartY = 0;
            int startX = mirrorCopies ? -(countX - 1) : 0;
            int startY = mirrorCopies ? -(countY - 1) : 0;

            float currentSeconds = (float)frame / fps;
            float visibleLimit = totalCopies;
            if (sequentialShow && intervalSeconds > 0) visibleLimit = (currentSeconds / intervalSeconds) + 1;

            for (int cy = 0; cy < actualCountY; cy++)
            {
                for (int cx = 0; cx < actualCountX; cx++)
                {
                    int flatIndex = cy * actualCountX + cx;
                    float stepIndex = indices[flatIndex];
                    if (sequentialShow && stepIndex >= visibleLimit) continue;

                    canvas.Save();
                    int x = startX + cx; int y = startY + cy;
                    float maxStep = orderMode == OrderMode.Mirror ? (totalCopies - 1) / 2.0f : (totalCopies - 1);
                    if (maxStep == 0) maxStep = 1;
                    float progress = stepIndex / maxStep;

                    float posX = layoutStartX + (x * effectivePadX) + (y * rowOffX);
                    float posY = layoutStartY + (y * effectivePadY) + (x * colOffY);
                    canvas.Translate(posX, posY);

                    if (stepRotate != 0) canvas.RotateDegrees(stepRotate * stepIndex, center.X, center.Y);
                    if (stepScale != 1.0f)
                    {
                        float currentScale = (float)Math.Pow(stepScale, stepIndex);
                        canvas.Scale(currentScale, currentScale, center.X, center.Y);
                    }

                    float currentB = Math.Max(0, startBrightness + (endBrightness - startBrightness) * progress);
                    byte currentAlpha = (byte)Math.Clamp(solidColor.Alpha * (1.0f - progress * (1.0f - endOpacity)), 0, 255);

                    if (visualizer)
                    {
                        drawPaint.Color = SKColor.FromHsv(progress * 300f, 100, 100, currentAlpha);
                    }
                    else
                    {
                        byte r = (byte)Math.Clamp(solidColor.Red * currentB, 0, 255);
                        byte g = (byte)Math.Clamp(solidColor.Green * currentB, 0, 255);
                        byte b = (byte)Math.Clamp(solidColor.Blue * currentB, 0, 255);
                        drawPaint.Color = new SKColor(r, g, b, currentAlpha);
                    }

                    canvas.DrawPath(centeredPath, drawPaint);
                    canvas.Restore();
                }
            }

            _outD2DBitmap?.Dispose();
            _outD2DBitmap = dc.CreateBitmap(new SizeI(maxOutW, maxOutH), outBitmap.GetPixels(), outBitmap.RowBytes, new BitmapProperties(new Vortice.DCommon.PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied)));

            if (_mapTransformEffect != null && _outD2DBitmap != null)
            {
                _mapTransformEffect.SetInput(0, _outD2DBitmap, true);
                // 中央合わせの逆変換
                _mapTransformEffect.TransformMatrix = Matrix3x2.CreateTranslation(left - drawOffsetX + pB.Left, top - drawOffsetY + pB.Top);
                _isEffectReady = true;
            }

            return desc.DrawDescription;
        }

        public void ClearInput() { _input = null; _isEffectReady = false; _mapTransformEffect?.SetInput(0, null, true); }
        public void Dispose()
        {
            _transformOutput?.Dispose(); _transformOutput = null; _mapTransformEffect?.Dispose(); _mapTransformEffect = null;
            _outD2DBitmap?.Dispose(); _outD2DBitmap = null;
        }
    }
}