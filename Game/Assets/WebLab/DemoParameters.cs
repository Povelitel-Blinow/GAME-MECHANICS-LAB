using System;
using System.Linq;
using Player;
using UnityEngine;

namespace WebLab
{
    internal sealed class DemoParameters
    {
        private const string Movement = "Бег";
        private const string Jump = "Прыжок";
        private const string Dash = "Рывок";
        private const string Visual = "Визуальные эффекты";
        private const string Speed = "ед./с";
        private const string Acceleration = "ед./с²";

        private readonly Parameter[] movement;
        private readonly Parameter[] jump;
        private readonly Parameter[] dash;
        private readonly Parameter[] all;

        public DemoParameters(PlayerSettings settings, PlayerController player)
        {
            movement = new[]
            {
                Number("moveSpeed", "Максимальная скорость", Movement, Speed, 1, 16, .1f, () => settings.moveSpeed, v => settings.moveSpeed = v),
                Number("moveAcceleration", "Ускорение", Movement, Acceleration, 4, 100, 1, () => settings.moveAcceleration, v => settings.moveAcceleration = v),
                Number("idleDeceleration", "Торможение", Movement, Acceleration, 4, 100, 1, () => settings.idleDeceleration, v => settings.idleDeceleration = v)
            };

            jump = new[]
            {
                Number("jumpSpeed", "Начальная скорость прыжка", Jump, Speed, 2, 15, .1f, () => settings.jumpSpeed, v => settings.jumpSpeed = v),
                Number("jumpAirAcceleration", "Управление в воздухе", Jump, Acceleration, 0, 80, 1, () => settings.jumpAirAcceleration, v => settings.jumpAirAcceleration = v),
                Number("jumpRiseGravity", "Гравитация на подъёме", Jump, "×", .5f, 6, .1f, () => settings.jumpRiseGravity, v => settings.jumpRiseGravity = v),
                Number("jumpFallGravity", "Гравитация при падении", Jump, "×", .5f, 6, .1f, () => settings.jumpFallGravity, v => settings.jumpFallGravity = v),
                Number("coyoteTime", "Coyote time", Jump, "с", 0, .35f, .01f, () => settings.coyoteTime, v => settings.coyoteTime = v),
                Number("jumpBufferTime", "Буфер прыжка", Jump, "с", 0, .35f, .01f, () => settings.jumpBufferTime, v => settings.jumpBufferTime = v),
                Number("jumpReleaseSpeedMultiplier", "Скорость после отпускания", Jump, "×", 0, 1, .01f, () => settings.jumpReleaseSpeedMultiplier, v => settings.jumpReleaseSpeedMultiplier = v)
            };

            dash = new[]
            {
                Number("dashSpeed", "Скорость рывка", Dash, Speed, 4, 32, .1f, () => settings.dashSpeed, v => settings.dashSpeed = v),
                Number("dashDuration", "Длительность", Dash, "с", .04f, .5f, .01f, () => settings.dashDuration, v => settings.dashDuration = v),
                Number("dashCooldown", "Перезарядка", Dash, "с", 0, 1.5f, .01f, () => settings.dashCooldown, v => settings.dashCooldown = v),
                Number("dashExitSpeed", "Скорость на выходе", Dash, Speed, 0, 16, .1f, () => settings.dashExitSpeed, v => settings.dashExitSpeed = v),
                Toggle("airDashEnabled", "Рывок в воздухе", Dash, () => player.AirDashEnabled, v => player.AirDashEnabled = v)
            };

            var visual = new[]
            {
                Toggle("animatorEnabled", "Анимация персонажа", Visual, () => player.AnimatorEnabled, v => player.AnimatorEnabled = v),
                Toggle("dashEffectEnabled", "Растяжение в рывке", Visual, () => player.DashEffectEnabled, v => player.DashEffectEnabled = v),
                Number("maxLeanAngle", "Угол наклона", Visual, "°", 0, 35, 1, () => settings.maxLeanAngle, v => settings.maxLeanAngle = v),
                Number("leanSmoothTime", "Сглаживание наклона", Visual, "с", 0, .5f, .01f, () => settings.leanSmoothTime, v => settings.leanSmoothTime = v),
                Number("moveTurnDuration", "Длительность поворота", Visual, "с", 0, .5f, .01f, () => settings.moveTurnDuration, v => settings.moveTurnDuration = v),
                Number("squashAmount", "Сила деформации", Visual, "×", 0, .65f, .01f, () => settings.squashAmount, v => settings.squashAmount = v),
                Number("squashDuration", "Время восстановления формы", Visual, "с", 0, .5f, .01f, () => settings.squashDuration, v => settings.squashDuration = v)
            };
            all = movement.Concat(jump).Concat(dash).Concat(visual).ToArray();
        }

        public Parameter[] For(string mechanic) => mechanic switch
        {
            "movement" => movement,
            "jump" => jump,
            "dash" => dash,
            "polish" => all,
            _ => Array.Empty<Parameter>()
        };

        public void ResetAll()
        {
            foreach (Parameter parameter in all)
            {
                parameter.Reset();
            }
        }

        private static Parameter Number(string id, string name, string group, string unit, float min, float max,
            float step, Func<float> read, Action<float> write)
        {
            return new Parameter(id, name, group, unit, "number", min, max, step, read, write);
        }

        private static Parameter Toggle(string id, string name, string group, Func<bool> read, Action<bool> write)
        {
            return new Parameter(id, name, group, "", "bool", 0, 1, 1, () => read() ? 1 : 0, value => write(value == 1));
        }

        internal sealed class Parameter
        {
            private ParameterData data;
            private readonly Func<float> read;
            private readonly Action<float> write;

            public string Id => data.id;
            public string Type => data.type;
            public float Value => read();

            public Parameter(string id, string name, string group, string unit, string type, float min, float max,
                float step, Func<float> read, Action<float> write)
            {
                this.read = read;
                this.write = write;
                data = new ParameterData
                {
                    id = id, name = name, group = group, unit = unit, type = type,
                    min = min, max = max, step = step, defaultValue = read()
                };
            }

            public ParameterData Describe()
            {
                data.value = read();
                return data;
            }

            public void Set(float value)
            {
                float clamped = Mathf.Clamp(value, data.min, data.max);
                float steps = Mathf.Round((clamped - data.min) / data.step);
                write(Mathf.Clamp(data.min + steps * data.step, data.min, data.max));
            }

            public void Reset() => write(data.defaultValue);
        }

        [Serializable]
        internal struct ParameterData
        {
            public string id;
            public string name;
            public string group;
            public string unit;
            public string type;
            public float min;
            public float max;
            public float step;
            public float value;
            public float defaultValue;
        }
    }
}
