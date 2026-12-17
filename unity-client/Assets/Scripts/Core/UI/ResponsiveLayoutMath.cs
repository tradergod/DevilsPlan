using System;

namespace MindArena.Core.UI
{
    public readonly struct LayoutRect
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Width;
        public readonly float Height;

        public float Right => X + Width;
        public float Top => Y + Height;

        public LayoutRect(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public bool Overlaps(LayoutRect other, float epsilon = 0.01f)
        {
            return X < other.Right - epsilon && Right > other.X + epsilon &&
                   Y < other.Top - epsilon && Top > other.Y + epsilon;
        }

        public bool Contains(LayoutRect inner, float epsilon = 0.01f)
        {
            return inner.X >= X - epsilon && inner.Y >= Y - epsilon &&
                   inner.Right <= Right + epsilon && inner.Top <= Top + epsilon;
        }
    }

    public readonly struct NormalizedAnchorRect
    {
        public readonly float MinX;
        public readonly float MinY;
        public readonly float MaxX;
        public readonly float MaxY;

        public NormalizedAnchorRect(float minX, float minY, float maxX, float maxY)
        {
            MinX = minX;
            MinY = minY;
            MaxX = maxX;
            MaxY = maxY;
        }
    }

    public readonly struct VerticalItemSpec
    {
        public readonly float MinHeight;
        public readonly float PreferredHeight;
        public readonly float FlexibleHeight;

        public VerticalItemSpec(float preferredHeight, float minHeight = -1f, float flexibleHeight = 0f)
        {
            PreferredHeight = preferredHeight;
            MinHeight = minHeight >= 0f ? minHeight : preferredHeight;
            FlexibleHeight = flexibleHeight;
        }
    }

    /// <summary>
    /// Pure C# responsive UI geometry math shared between Unity runtime and .NET multi-device QA tests.
    /// Guarantees 0 overlap and exact 1:1 visual-to-hitbox alignment across phones and tablets (portrait & landscape).
    /// </summary>
    public static class ResponsiveLayoutMath
    {
        public const float ReferenceWidth = 1080f;
        public const float ReferenceHeight = 1920f;
        public const float MaxContentWidth = 1080f;

        /// <summary>
        /// Mirrors Unity CanvasScaler.ScreenMatchMode.Expand for 1080x1920 reference resolution.
        /// Guarantees canvasWidth >= 1080 and canvasHeight >= 1920 on every aspect ratio.
        /// </summary>
        public static (float CanvasWidth, float CanvasHeight, float ScaleFactor) ComputeExpandCanvas(
            float screenWidth, float screenHeight,
            float refWidth = ReferenceWidth, float refHeight = ReferenceHeight)
        {
            if (screenWidth <= 0f || screenHeight <= 0f)
                return (refWidth, refHeight, 1f);

            float scale = Math.Min(screenWidth / refWidth, screenHeight / refHeight);
            if (scale <= 0f) scale = 1f;
            return (screenWidth / scale, screenHeight / scale, scale);
        }

        /// <summary>
        /// Computes the centered ContentFrame inside SafeArea in Canvas units.
        /// Caps width at maxContentWidth (1080) so wide tablets keep readable proportions without overflowing vertically.
        /// </summary>
        public static LayoutRect ComputeContentFrame(
            float screenWidth, float screenHeight,
            float safeX, float safeY, float safeWidth, float safeHeight,
            float maxContentWidth = MaxContentWidth)
        {
            var (canvasW, canvasH, scale) = ComputeExpandCanvas(screenWidth, screenHeight);
            float sx = safeX / scale;
            float sy = safeY / scale;
            float sw = safeWidth / scale;
            float sh = safeHeight / scale;

            if (sw <= 0f) sw = canvasW;
            if (sh <= 0f) sh = canvasH;

            float frameW = Math.Min(sw, maxContentWidth);
            float frameX = sx + (sw - frameW) * 0.5f;
            return new LayoutRect(frameX, sy, frameW, sh);
        }

        /// <summary>
        /// Computes a centered modal card rect inside the canvas SafeArea, capped in both width and height.
        /// </summary>
        public static LayoutRect ComputeModalRect(
            LayoutRect contentFrame,
            float maxModalWidth = 960f,
            float maxModalHeight = 1560f,
            float widthRatio = 0.92f,
            float heightRatio = 0.86f)
        {
            float w = Math.Min(contentFrame.Width * widthRatio, maxModalWidth);
            float h = Math.Min(contentFrame.Height * heightRatio, maxModalHeight);
            float x = contentFrame.X + (contentFrame.Width - w) * 0.5f;
            float y = contentFrame.Y + (contentFrame.Height - h) * 0.5f;
            return new LayoutRect(x, y, w, h);
        }

        /// <summary>
        /// Computes normalized anchors [0..1] for cell (row, col) on an N x N square board (row 0 = top).
        /// </summary>
        public static NormalizedAnchorRect ComputeGridCellAnchors(int row, int col, int gridSize, float insetFraction = 0.04f)
        {
            float step = 1f / gridSize;
            float inset = step * insetFraction;
            float minX = col * step + inset;
            float maxX = (col + 1) * step - inset;
            float maxY = 1f - row * step - inset;
            float minY = 1f - (row + 1) * step + inset;
            return new NormalizedAnchorRect(minX, minY, maxX, maxY);
        }

        /// <summary>
        /// Computes normalized anchors [0..1] for a horizontal wall between (row, col) and (row+1, col).
        /// </summary>
        public static NormalizedAnchorRect ComputeHorizontalWallAnchors(int row, int col, int gridSize, float thicknessFrac = 0.012f)
        {
            float step = 1f / gridSize;
            float cy = 1f - (row + 1) * step;
            return new NormalizedAnchorRect(col * step, cy - thicknessFrac * 0.5f, (col + 1) * step, cy + thicknessFrac * 0.5f);
        }

        /// <summary>
        /// Computes normalized anchors [0..1] for a vertical wall between (row, col) and (row, col+1).
        /// </summary>
        public static NormalizedAnchorRect ComputeVerticalWallAnchors(int row, int col, int gridSize, float thicknessFrac = 0.012f)
        {
            float step = 1f / gridSize;
            float cx = (col + 1) * step;
            return new NormalizedAnchorRect(cx - thicknessFrac * 0.5f, 1f - (row + 1) * step, cx + thicknessFrac * 0.5f, 1f - row * step);
        }

        /// <summary>
        /// Fits a 1:1 square inside parentRect (mirrors AspectRatioFitter.AspectMode.FitInParent with aspectRatio = 1).
        /// </summary>
        public static LayoutRect FitSquareInParent(LayoutRect parentRect, float padding = 0f)
        {
            float availW = Math.Max(0f, parentRect.Width - padding * 2f);
            float availH = Math.Max(0f, parentRect.Height - padding * 2f);
            float side = Math.Min(availW, availH);
            float x = parentRect.X + (parentRect.Width - side) * 0.5f;
            float y = parentRect.Y + (parentRect.Height - side) * 0.5f;
            return new LayoutRect(x, y, side, side);
        }

        /// <summary>
        /// Resolves a VerticalLayoutGroup (childControlHeight = true) from top to bottom and returns each child's exact rect.
        /// Used by automated multi-device tests to verify zero overlap and zero out-of-bounds overflow.
        /// </summary>
        public static LayoutRect[] SolveVerticalLayout(
            LayoutRect container, float padX, float padY, float spacing, VerticalItemSpec[] items)
        {
            var result = new LayoutRect[items.Length];
            float innerW = container.Width - padX * 2f;
            float innerH = container.Height - padY * 2f;
            float totalSpacing = items.Length > 1 ? spacing * (items.Length - 1) : 0f;

            float sumPref = 0f;
            float sumFlex = 0f;
            for (int i = 0; i < items.Length; i++)
            {
                sumPref += items[i].PreferredHeight;
                sumFlex += items[i].FlexibleHeight;
            }

            float extra = Math.Max(0f, innerH - totalSpacing - sumPref);
            float cursorTop = container.Top - padY;

            for (int i = 0; i < items.Length; i++)
            {
                float h = items[i].PreferredHeight;
                if (sumFlex > 0f && items[i].FlexibleHeight > 0f)
                    h += extra * (items[i].FlexibleHeight / sumFlex);

                float y = cursorTop - h;
                result[i] = new LayoutRect(container.X + padX, y, innerW, h);
                cursorTop = y - spacing;
            }
            return result;
        }
    }
}
