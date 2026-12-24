using System;
using GameAI.Net.Core;

namespace GameAI.Net.FastCalc
{
    public enum OpCode : byte
    {
        // stack ops
        PushConst,
        LoadFloat,// arg:int key
        LoadIntToFloat,// arg:int key
                       // arithmetic
        Add, Sub, Mul, Div,
        Min, Max,
        // comparisons (push 1.0f or 0.0f)
        Gt, Lt, Ge, Le, Eq, Ne,
        // boolean on floats (0/!=0)
        And, Or,
        Not
    }

    public readonly struct Instruction
    {
        public readonly OpCode Op;
        public readonly int ArgI;
        public readonly float ArgF;

        public Instruction(OpCode op, int argI = 0, float argF = 0)
        {
            Op = op;
            ArgI = argI;
            ArgF = argF;
        }
    }

    /// <summary>
    /// Программа условия/utility в виде bytecode.
    /// Оценка без аллокаций:stackalloc стек.
    /// </summary>
    public sealed class ConditionProgram
    {
        public Instruction[] Code { get; }

        public ConditionProgram(Instruction[] code)
        {
            Code = code ?? throw new ArgumentNullException(nameof(code));
        }


        public float Eval(in TickContextSoA ctx)
        {
            Span<float> stack = stackalloc float[64];
            int sp = 0;

            var bb = ctx.Blackboard;
            int agent = ctx.Agent;
            var code = Code;

            for (int ip = 0; ip < code.Length; ip++)
            {
                var ins = code[ip];
                switch (ins.Op)
                {
                    case OpCode.PushConst:
                        stack[sp++] = ins.ArgF;
                        break;

                    case OpCode.LoadFloat:
                        stack[sp++] = bb.GetFloat(agent, ins.ArgI);
                        break;

                    case OpCode.LoadIntToFloat:
                        stack[sp++] = bb.GetInt(agent, ins.ArgI);
                        break;

                    case OpCode.Add:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a + b; }
                        break;
                    case OpCode.Sub:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a - b; }
                        break;
                    case OpCode.Mul:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a * b; }
                        break;
                    case OpCode.Div:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = b != 0 ? (a / b) : 0f; }
                        break;

                    case OpCode.Min:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = System.MathF.Min(a, b); }
                        break;
                    case OpCode.Max:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = System.MathF.Max(a, b); }
                        break;

                    case OpCode.Gt:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a > b ? 1f : 0f; }
                        break;
                    case OpCode.Lt:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a < b ? 1f : 0f; }
                        break;
                    case OpCode.Ge:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a >= b ? 1f : 0f; }
                        break;
                    case OpCode.Le:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a <= b ? 1f : 0f; }
                        break;
                    case OpCode.Eq:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a == b ? 1f : 0f; }
                        break;
                    case OpCode.Ne:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a != b ? 1f : 0f; }
                        break;

                    case OpCode.And:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = (a != 0f && b != 0f) ? 1f : 0f; }
                        break;
                    case OpCode.Or:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = (a != 0f || b != 0f) ? 1f : 0f; }
                        break;
                    case OpCode.Not:
                        { float a = stack[--sp]; stack[sp++] = (a == 0f) ? 1f : 0f; }
                        break;

                    default:
                        throw new System.InvalidOperationException($"Unknown opcode:{ins.Op}");
                }
            }

            return sp > 0 ? stack[sp - 1] : 0f;
        }

        /// <summary>Возвращает float (обычно 0/1 или utility score).</summary>
        public float Eval(in TickContext ctx)
        {
            // Для MVP ограничим глубину стека; при необходимости — расширить через ArrayPool
            Span<float> stack = stackalloc float[64];
            int sp = 0;

            var bb = ctx.Blackboard;
            var code = Code;

            for (int ip = 0; ip < code.Length; ip++)
            {
                var ins = code[ip];
                switch (ins.Op)
                {
                    case OpCode.PushConst:
                        stack[sp++] = ins.ArgF;
                        break;

                    case OpCode.LoadFloat:
                        stack[sp++] = bb.GetFloat(ins.ArgI);
                        break;

                    case OpCode.LoadIntToFloat:
                        stack[sp++] = bb.GetInt(ins.ArgI);
                        break;

                    case OpCode.Add:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a + b; }
                        break;

                    case OpCode.Sub:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a - b; }
                        break;

                    case OpCode.Mul:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a * b; }
                        break;

                    case OpCode.Div:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = b != 0 ? (a / b) : 0f; }
                        break;

                    case OpCode.Min:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = MathF.Min(a, b); }
                        break;

                    case OpCode.Max:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = MathF.Max(a, b); }
                        break;

                    case OpCode.Gt:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a > b ? 1f : 0f; }
                        break;

                    case OpCode.Lt:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a < b ? 1f : 0f; }
                        break;

                    case OpCode.Ge:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a >= b ? 1f : 0f; }
                        break;

                    case OpCode.Le:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a <= b ? 1f : 0f; }
                        break;

                    case OpCode.Eq:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a == b ? 1f : 0f; }
                        break;

                    case OpCode.Ne:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = a != b ? 1f : 0f; }
                        break;

                    case OpCode.And:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = (a != 0f && b != 0f) ? 1f : 0f; }
                        break;

                    case OpCode.Or:
                        { float b = stack[--sp]; float a = stack[--sp]; stack[sp++] = (a != 0f || b != 0f) ? 1f : 0f; }
                        break;

                    case OpCode.Not:
                        { float a = stack[--sp]; stack[sp++] = (a == 0f) ? 1f : 0f; }
                        break;

                    default:
                        throw new InvalidOperationException($"Unknown opcode:{ins.Op}");
                }
            }

            return sp > 0 ? stack[sp - 1] : 0f;
        }
    }
}
