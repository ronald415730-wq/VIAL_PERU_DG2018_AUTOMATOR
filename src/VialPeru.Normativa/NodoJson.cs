// =====================================================================================
//  Lector JSON mínimo y sin dependencias (sustituye a System.Text.Json).
//  En Civil 3D 2024 (.NET Framework 4.8) System.Text.Json y sus dependencias
//  (System.Memory, Unsafe...) chocan con las versiones que ya carga AutoCAD:
//  "Could not load file or assembly 'System.Text.Json, Version=8.0.0.0'".
//  Admite comentarios // y /* */ y comas finales, como el DG2018.json editable.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace VialPeru.Normativa
{
    public enum TipoJson { Objeto, Lista, Texto, Numero, Logico, Nulo }

    public sealed class PropiedadJson
    {
        public string Name { get; }
        public NodoJson Value { get; }
        public PropiedadJson(string nombre, NodoJson valor) { Name = nombre; Value = valor; }
    }

    public sealed class NodoJson
    {
        public TipoJson Tipo { get; private set; }
        private List<PropiedadJson> _props;
        private List<NodoJson> _items;
        private string _texto;
        private double _numero;
        private bool _logico;

        public NodoJson GetProperty(string nombre)
        {
            if (TryGetProperty(nombre, out var v)) return v;
            throw new KeyNotFoundException($"No existe la clave '{nombre}' en DG2018.json.");
        }

        public bool TryGetProperty(string nombre, out NodoJson valor)
        {
            valor = null;
            if (Tipo != TipoJson.Objeto) return false;
            foreach (var p in _props) if (p.Name == nombre) { valor = p.Value; return true; }
            return false;
        }

        public NodoJson this[int i] => Tipo == TipoJson.Lista ? _items[i] : throw new InvalidOperationException("El valor no es una lista.");
        public int GetArrayLength() => Tipo == TipoJson.Lista ? _items.Count : throw new InvalidOperationException("El valor no es una lista.");
        public IEnumerable<PropiedadJson> EnumerateObject() => Tipo == TipoJson.Objeto ? _props : throw new InvalidOperationException("El valor no es un objeto.");
        public IEnumerable<NodoJson> EnumerateArray() => Tipo == TipoJson.Lista ? _items : throw new InvalidOperationException("El valor no es una lista.");

        public double GetDouble() => Tipo == TipoJson.Numero ? _numero : throw new InvalidOperationException("El valor no es un número.");
        public string GetString() => Tipo == TipoJson.Texto ? _texto : Tipo == TipoJson.Nulo ? null : throw new InvalidOperationException("El valor no es texto.");
        public bool GetBoolean() => Tipo == TipoJson.Logico ? _logico : throw new InvalidOperationException("El valor no es lógico.");

        // ------------------------------------------------------------------ lector
        public static NodoJson Parse(string json)
        {
            int i = 0;
            var r = Valor(json, ref i);
            Espacios(json, ref i);
            if (i < json.Length) throw Error(json, i, "texto sobrante");
            return r;
        }

        private static FormatException Error(string s, int i, string que)
        {
            int linea = 1; for (int k = 0; k < i && k < s.Length; k++) if (s[k] == '\n') linea++;
            return new FormatException($"DG2018.json: {que} (línea {linea}).");
        }

        private static void Espacios(string s, ref int i)
        {
            while (i < s.Length)
            {
                char c = s[i];
                if (char.IsWhiteSpace(c) || c == '﻿') i++;
                else if (c == '/' && i + 1 < s.Length && s[i + 1] == '/') { while (i < s.Length && s[i] != '\n') i++; }
                else if (c == '/' && i + 1 < s.Length && s[i + 1] == '*')
                {
                    int f = s.IndexOf("*/", i + 2, StringComparison.Ordinal);
                    if (f < 0) throw Error(s, i, "comentario sin cerrar");
                    i = f + 2;
                }
                else break;
            }
        }

        private static NodoJson Valor(string s, ref int i)
        {
            Espacios(s, ref i);
            if (i >= s.Length) throw Error(s, i, "fin inesperado");
            char c = s[i];
            if (c == '{')
            {
                var n = new NodoJson { Tipo = TipoJson.Objeto, _props = new List<PropiedadJson>() };
                i++;
                while (true)
                {
                    Espacios(s, ref i);
                    if (i < s.Length && s[i] == '}') { i++; return n; }
                    if (i >= s.Length || s[i] != '"') throw Error(s, i, "se esperaba una clave entre comillas");
                    string k = Texto(s, ref i);
                    Espacios(s, ref i);
                    if (i >= s.Length || s[i] != ':') throw Error(s, i, "se esperaba ':'");
                    i++;
                    n._props.Add(new PropiedadJson(k, Valor(s, ref i)));
                    Espacios(s, ref i);
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    if (i < s.Length && s[i] == '}') { i++; return n; }
                    throw Error(s, i, "se esperaba ',' o '}'");
                }
            }
            if (c == '[')
            {
                var n = new NodoJson { Tipo = TipoJson.Lista, _items = new List<NodoJson>() };
                i++;
                while (true)
                {
                    Espacios(s, ref i);
                    if (i < s.Length && s[i] == ']') { i++; return n; }
                    n._items.Add(Valor(s, ref i));
                    Espacios(s, ref i);
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    if (i < s.Length && s[i] == ']') { i++; return n; }
                    throw Error(s, i, "se esperaba ',' o ']'");
                }
            }
            if (c == '"') return new NodoJson { Tipo = TipoJson.Texto, _texto = Texto(s, ref i) };
            if (Palabra(s, ref i, "true")) return new NodoJson { Tipo = TipoJson.Logico, _logico = true };
            if (Palabra(s, ref i, "false")) return new NodoJson { Tipo = TipoJson.Logico, _logico = false };
            if (Palabra(s, ref i, "null")) return new NodoJson { Tipo = TipoJson.Nulo };
            int ini = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (i > ini && double.TryParse(s.Substring(ini, i - ini), NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
                return new NodoJson { Tipo = TipoJson.Numero, _numero = d };
            throw Error(s, ini, "valor no válido");
        }

        private static bool Palabra(string s, ref int i, string p)
        {
            if (string.CompareOrdinal(s, i, p, 0, p.Length) != 0) return false;
            i += p.Length;
            return true;
        }

        private static string Texto(string s, ref int i)
        {
            var sb = new StringBuilder();
            i++;   // comilla inicial
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                if (i >= s.Length) break;
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        if (i + 4 > s.Length) throw Error(s, i, "escape \\u incompleto");
                        sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        i += 4;
                        break;
                    default: sb.Append(e); break;   // \" \\ \/
                }
            }
            throw Error(s, i, "texto sin cerrar");
        }
    }
}
