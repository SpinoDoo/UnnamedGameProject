using Godot;

public partial class RangeIndicator : Node2D
{
    private enum Mode
    {
        None,
        Arc,
        Circle,
        Rect,
    }

    // Look
    [Export] public Color WindupColor = new Color(1f, 1f, 1f, 0.15f);
    [Export] public Color ActiveColor = new Color(1f, 0.35f, 0.25f, 0.55f);
    [Export] public int Segments = 24;

    private Vector2[] _points;
    private Color _color;
    private float _radius;
    private Vector2 _rectSize;
    private Mode _mode = Mode.None;

    // Lifecycle
    public override void _Ready()
    {
        _points = new Vector2[Segments + 2];
        Visible = false;
    }

    // Show / hide
    public void ShowArc(Vector2 direction, float radius, float arcDegrees, bool active)
    {
        _radius = radius;

        if (arcDegrees >= 359f)
        {
            _mode = Mode.Circle;
        }
        else
        {
            _mode = Mode.Arc;
            float arc = Mathf.DegToRad(arcDegrees);
            _points[0] = Vector2.Zero;
            for (int i = 0; i <= Segments; i++)
            {
                float angle = -arc * 0.5f + arc * i / Segments;
                _points[i + 1] = Vector2.FromAngle(angle) * radius;
            }
        }

        Display(direction, active);
    }

    public void ShowRect(Vector2 direction, float length, float width, bool active)
    {
        _mode = Mode.Rect;
        _rectSize = new Vector2(length, width);
        Display(direction, active);
    }

    public void HideShape()
    {
        _mode = Mode.None;
        Visible = false;
    }

    private void Display(Vector2 direction, bool active)
    {
        Rotation = direction.Angle();
        _color = active ? ActiveColor : WindupColor;
        Visible = true;
        QueueRedraw();
    }

    // Draw
    public override void _Draw()
    {
        switch (_mode)
        {
            case Mode.Arc:
                DrawColoredPolygon(_points, _color);
                break;
            case Mode.Circle:
                DrawCircle(Vector2.Zero, _radius, _color);
                break;
            case Mode.Rect:
                DrawRect(new Rect2(0f, -_rectSize.Y * 0.5f, _rectSize.X, _rectSize.Y), _color);
                break;
        }
    }
}