using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Nefarius.ViGEm.Client.Targets.Xbox360;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Desktop.Helpers.Converters
{
    public class Xbox360SliderToIntConverter : ValueConverter<Xbox360Slider, int>
    {
        public Xbox360SliderToIntConverter()
            : base(button => button.Id, id => FromId(id)) { }

        internal static Xbox360Slider FromId(int id) => id switch
        {
            0 => Xbox360Slider.LeftTrigger,
            1 => Xbox360Slider.RightTrigger,
            _ => throw new InvalidOperationException()
        };
    }

    public class Xbox360SliderToJsonIntConverter : JsonConverter<Xbox360Slider>
    {
        public override Xbox360Slider? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.Number || !reader.TryGetInt32(out var id))
                throw new JsonException("Expected an integer Xbox360Slider id.");

            try
            {
                return Xbox360SliderToIntConverter.FromId(id);
            }
            catch (InvalidOperationException ex)
            {
                throw new JsonException($"Unknown Xbox360Slider id: {id}.", ex);
            }
        }

        public override void Write(Utf8JsonWriter writer, Xbox360Slider value, JsonSerializerOptions options)
        {
            writer.WriteNumberValue(value.Id);
        }
    }
}
