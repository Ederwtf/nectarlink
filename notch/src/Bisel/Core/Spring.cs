namespace Bisel.Core;

/// <summary>
/// A spring described the way a designer thinks of it: <c>response</c> is about how long it takes (seconds), <c>damping</c> how much it swings (1: not at all).
/// It keeps its speed when the goal changes, so a movement can be turned around halfway without a jump. Solved exactly, so a late frame lands in the right place.
/// </summary>
public struct Spring
{
    double _value, _speed, _goal, _omega, _zeta;
    bool _moving; // so that a field nobody set yet stands still at 0

    public Spring(double value) => (_value, _goal, _omega, _zeta) = (value, value, 2 * Math.PI / 0.4, 1);

    public readonly double Value => _value;
    public readonly double Speed => _speed;
    public readonly double Goal => _goal;
    /// <summary>Close enough to its goal, and slow enough, to stand there.</summary>
    public readonly bool Resting => !_moving;

    /// <summary>Goes to <paramref name="goal"/> from wherever it is, at the speed it has.</summary>
    public void To(double goal, double response, double damping)
    {
        _omega = 2 * Math.PI / Math.Max(0.02, response);
        _zeta = Math.Clamp(damping, 0.05, 1);
        if (goal != _goal || _value != goal) _moving = true;
        _goal = goal;
    }

    /// <summary>Stands at <paramref name="value"/> at once.</summary>
    public void Set(double value) => (_value, _goal, _speed, _moving) = (value, value, 0, false);

    /// <summary>A push: the speed changes, the goal does not.</summary>
    public void Kick(double speed)
    {
        if (_omega == 0) (_omega, _zeta) = (2 * Math.PI / 0.4, 1);
        _speed += speed;
        _moving = true;
    }

    /// <summary>Moves on by <paramref name="seconds"/>. <paramref name="near"/>: the distance from the goal nobody can see.</summary>
    public double Step(double seconds, double near = 0.001)
    {
        if (!_moving || seconds <= 0) return _value;
        double x = _value - _goal, v = _speed;
        if (_zeta < 1)
        {
            var w = _omega * Math.Sqrt(1 - _zeta * _zeta);
            var b = (v + _zeta * _omega * x) / w;
            double fall = Math.Exp(-_zeta * _omega * seconds), cos = Math.Cos(w * seconds), sin = Math.Sin(w * seconds);
            _value = _goal + fall * (x * cos + b * sin);
            _speed = fall * (v * cos - (_zeta * _omega * b + x * w) * sin); // the derivative of the line above
        }
        else
        {
            var b = v + _omega * x;
            var fall = Math.Exp(-_omega * seconds);
            _value = _goal + fall * (x + b * seconds);
            _speed = fall * (v - _omega * b * seconds);
        }
        if (Math.Abs(_value - _goal) < near && Math.Abs(_speed) < near * 12) Set(_goal);
        return _value;
    }
}
