#include "demogobbler.h"
#include "demogobbler/conversions.h"
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <math.h>
#include <stdint.h>
typedef struct
{
    FILE *output;
    int first_record, current_tick, stop_seen, header_seen;
    unsigned packet_count, game_event_count, entity_update_count, property_error_count;
    int userinfo_table_id, next_table_id;
} extraction_context;
/* Return the length of a valid UTF-8 sequence, or zero for an invalid leading byte. */
static unsigned utf8_sequence_length(const unsigned char *s)
{
    unsigned char first = s[0];
    unsigned length;
    if (first >= 0xc2 && first <= 0xdf) length = 2;
    else if (first >= 0xe0 && first <= 0xef) length = 3;
    else if (first >= 0xf0 && first <= 0xf4) length = 4;
    else return 0;

    for (unsigned i = 1; i < length; i++)
    {
        if (s[i] < 0x80 || s[i] > 0xbf) return 0;
        if (i == 1 && ((first == 0xe0 && s[i] < 0xa0) || (first == 0xed && s[i] > 0x9f) ||
                       (first == 0xf0 && s[i] < 0x90) || (first == 0xf4 && s[i] > 0x8f))) return 0;
    }
    return length;
}

/* Preserve valid UTF-8 and escape controls and invalid bytes for valid JSON output. */
static void write_json_string(FILE *f, const char *s)
{
    fputc('"', f);
    if (s)
        for (; *s; s++)
        {
            unsigned char c = *s;
            if (c == '"' || c == 92)
            {
                fputc(92, f);
                fputc(c, f);
            }
            else if (c >= 128)
            {
                unsigned length = utf8_sequence_length((const unsigned char *)s);
                if (length)
                {
                    fwrite(s, 1, length, f);
                    s += length - 1;
                }
                else fprintf(f, "\\u%04x", c);
            }
            else if (c < 32 || c == 127)
                fprintf(f, "\\u%04x", c);
            else
                fputc(c, f);
        }
    fputc('"', f);
}
/* Write a finite number, or JSON null for non-finite values. */
static void write_json_number(FILE *f, double x)
{
    if (isfinite(x)) fprintf(f, "%.9g", x);
    else fputs("null", f);
}
/* Start a record at the current demo tick and manage record separators. */
static void begin_record(extraction_context *c, const char *k)
{
    if (!c->first_record) fputc(',', c->output);
    c->first_record = 0;
    fputs("\n{\"kind\":", c->output);
    write_json_string(c->output, k);
    fprintf(c->output, ",\"tick\":%d", c->current_tick);
}
/* Preserve the raw message payload as hexadecimal with its bit length. */
static void write_bitstream(FILE *f, dg_bitstream b)
{
    fprintf(f, "\"bitLength\":%lld,\"hex\":\"", (long long)dg_bitstream_bits_left(&b));
    while (dg_bitstream_bits_left(&b) > 0)
    {
        int n = dg_bitstream_bits_left(&b) > 8 ? 8 : (int)dg_bitstream_bits_left(&b);
        fprintf(f, "%02x", (unsigned)dg_bitstream_read_uint(&b, n));
    }
    fputc('"', f);
}
/* Serialize a decoded Source property according to its declared type. */
static void write_property_value(FILE *f, dg_sendprop *p, dg_prop_value_inner v)
{
    switch (p->proptype)
    {
    case sendproptype_int:
        if (p->flag_unsigned) fprintf(f, "%u", v.unsigned_val);
        else fprintf(f, "%d", v.signed_val);
        break;
    case sendproptype_float:
        write_json_number(f, dg_prop_to_float(p, v));
        break;
    case sendproptype_string:
        write_json_string(f, v.str_val ? v.str_val->str : NULL);
        break;
    case sendproptype_vector2:
        fputc('[', f);
        write_json_number(f, dg_prop_to_float(p, v.v2_val->x));
        fputc(',', f);
        write_json_number(f, dg_prop_to_float(p, v.v2_val->y));
        fputc(']', f);
        break;
    case sendproptype_vector3:
        fputc('[', f);
        write_json_number(f, dg_prop_to_float(p, v.v3_val->x));
        fputc(',', f);
        write_json_number(f, dg_prop_to_float(p, v.v3_val->y));
        fputc(',', f);
        if (p->flag_normal) fprintf(f, "%d", v.v3_val->_sign);
        else write_json_number(f, dg_prop_to_float(p, v.v3_val->z));
        fputc(']', f);
        break;
    case sendproptype_array:
        fputc('[', f);
        for (size_t i = 0; i < v.arr_val->array_size; i++)
        {
            if (i) fputc(',', f);
            write_property_value(f, p->array_prop, v.arr_val->values[i]);
        }
        fputc(']', f);
        break;
    default: fputs("null", f);
    }
}
/* Emit demo metadata and mark the header as observed. */
static void on_header(parser_state *s, dg_header *h)
{
    extraction_context *c = s->client_state;
    c->header_seen = 1;
    begin_record(c, "header");
    fprintf(c->output, ",\"demoProtocol\":%d,\"networkProtocol\":%d,\"ticks\":%d,\"frames\":%d,\"duration\":", h->demo_protocol, h->net_protocol, h->tick_count, h->frame_count);
    write_json_number(c->output, h->seconds);
    fputs(",\"map\":", c->output);
    write_json_string(c->output, h->map_name);
    fputs(",\"game\":", c->output);
    write_json_string(c->output, h->game_directory);
    fputs(",\"server\":", c->output);
    write_json_string(c->output, h->server_name);
    fputs(",\"client\":", c->output);
    write_json_string(c->output, h->client_name);
    fputc('}', c->output);
}
/* Track packet count and current demo tick. */
static void on_packet(parser_state *s, dg_packet *p)
{
    extraction_context *c = s->client_state;
    c->current_tick = p->preamble.tick;
    c->packet_count++;
}
/* Emit userinfo entries with their raw identity payloads when present. */
static void write_identity_snapshots(extraction_context *c, dg_sentry *s)
{
    for (unsigned i = 0; i < s->values_length; i++)
    {
        dg_sentry_value *v = s->values + i;
        begin_record(c, "identitySnapshot");
        fprintf(c->output, ",\"slot\":%u,\"hasUserData\":%s", v->entry_index, v->has_user_data ? "true" : "false");
        if (v->has_user_data)
        {
            fputc(',', c->output);
            write_bitstream(c->output, v->userdata);
        }
        fputc('}', c->output);
    }
}
/* Emit server console-variable names and values. */
static void write_server_configuration(extraction_context *c, packet_net_message *m)
{
    begin_record(c, "serverConfiguration");
    fputs(",\"values\":[", c->output);
    for (unsigned j = 0; j < m->message_net_setconvar.count; j++)
    {
        if (j) fputc(',', c->output);
        fputs("{\"name\":", c->output);
        write_json_string(c->output, m->message_net_setconvar.convars[j].name);
        fputs(",\"value\":", c->output);
        write_json_string(c->output, m->message_net_setconvar.convars[j].value);
        fputc('}', c->output);
    }
    fputs("]}", c->output);
}

/* Emit message-specific metadata and the original payload. */
static void write_network_message(extraction_context *c, packet_net_message *m, unsigned i, const char *k, dg_bitstream b)
{
    begin_record(c, k);
    fprintf(c->output, ",\"messageIndex\":%u,", i);
    if (m->mtype == svc_create_stringtable)
    {
        fputs("\"name\":", c->output);
        write_json_string(c->output, m->message_svc_create_stringtable.name);
        fputc(',', c->output);
    }
    if (m->mtype == svc_update_stringtable) fprintf(c->output, "\"tableId\":%u,", m->message_svc_update_stringtable.table_id);
    if (m->mtype == svc_user_message) fprintf(c->output, "\"messageType\":%u,", m->message_svc_user_message.msg_type);
    if (m->mtype == svc_game_event_list) fprintf(c->output, "\"eventCount\":%u,", m->message_svc_game_event_list.events);
    write_bitstream(c->output, b);
    fputc('}', c->output);
}

/* Dispatch supported network messages and track userinfo table identity. */
static void on_parsed_packet(parser_state *s, packet_parsed *p)
{
    extraction_context *c = s->client_state;
    c->current_tick = p->orig.preamble.tick;
    for (unsigned i = 0; i < p->message_count; i++)
    {
        packet_net_message *m = p->messages + i;
        dg_bitstream b;
        const char *k = NULL;
        switch (m->mtype)
        {
        case svc_game_event:
            k = "gameEvent";
            b = m->message_svc_game_event.data;
            c->game_event_count++;
            break;
        case svc_game_event_list:
            k = "eventSchema";
            b = m->message_svc_game_event_list.data;
            break;
        case svc_user_message:
            k = "userMessage";
            b = m->message_svc_user_message.data;
            break;
        case svc_create_stringtable:
            if (!strcmp(m->message_svc_create_stringtable.name, "userinfo"))
            {
                c->userinfo_table_id = c->next_table_id;
                write_identity_snapshots(c, &m->message_svc_create_stringtable.stringtable);
            }
            c->next_table_id++;
            k = "createStringTable";
            b = m->message_svc_create_stringtable.data;
            break;
        case svc_update_stringtable:
            if (c->userinfo_table_id >= 0 && m->message_svc_update_stringtable.table_id == (unsigned)c->userinfo_table_id)
                write_identity_snapshots(c, &m->message_svc_update_stringtable.parsed_sentry);
            k = "updateStringTable";
            b = m->message_svc_update_stringtable.data;
            break;
        case net_setconvar: write_server_configuration(c, m); break;
        default: break;
        }
        if (k)
        {
            write_network_message(c, m, i, k, b);
        }
    }
}
/* Serialize valid changed properties and count invalid property indices. */
static void write_entity_properties(extraction_context *c, dg_ent_update *u, dg_serverclass_data *d)
{
    int first = 1;
    for (size_t j = 0; j < u->prop_value_array_size; j++)
    {
        prop_value *v = u->prop_value_array + j;
        if (v->prop_index >= d->prop_count)
        {
            c->property_error_count++;
            continue;
        }
        dg_sendprop *p = d->props + v->prop_index;
        if (!first) fputc(',', c->output);
        first = 0;
        fprintf(c->output, "{\"index\":%u,\"name\":", v->prop_index);
        char name[1024];
        if (p->baseclass && p->proptype != sendproptype_datatable) snprintf(name, sizeof name, "%s.%s", p->baseclass->name, p->name);
        else snprintf(name, sizeof name, "%s", p->name);
        write_json_string(c->output, name);
        fputs(",\"value\":", c->output);
        write_property_value(c->output, p, v->value);
        fputc('}', c->output);
    }
}

/* Emit one relevant entity update and its changed properties. */
static void write_entity_update(extraction_context *c, dg_ent_update *u, dg_serverclass_data *d, const char *n)
{
    begin_record(c, "entityUpdate");
    c->entity_update_count++;
    fprintf(c->output, ",\"entity\":%d,\"updateType\":%zu,\"classId\":%d,\"handle\":%d,\"class\":", u->ent_index, u->update_type, u->datatable_id, u->handle);
    write_json_string(c->output, n);
    fputs(",\"properties\":[", c->output);
    write_entity_properties(c, u, d);
    fputs("]}", c->output);
}

/* Select the entity classes retained as gameplay evidence. */
static int is_relevant_entity_class(const char *n)
{
    return !(!n || !(strstr(n, "Player") || strstr(n, "Weapon") || strstr(n, "Grenade") || strstr(n, "Flashbang") ||
                     strstr(n, "C4") || strstr(n, "Team") || strstr(n, "GameRules") || strstr(n, "Ragdoll")));
}

/* Validate entity class references, emit relevant updates and explicit deletions. */
static void on_entity_updates(parser_state *s, dg_svc_packetentities_parsed *m)
{
    extraction_context *c = s->client_state;
    for (size_t i = 0; i < m->data.ent_updates_count; i++)
    {
        dg_ent_update *u = m->data.ent_updates + i;
        if (u->datatable_id < 0 || (unsigned)u->datatable_id >= s->entity_state.serverclass_count)
        {
            c->property_error_count++;
            continue;
        }
        dg_serverclass_data *d = s->entity_state.class_datas + u->datatable_id;
        const char *n = d->dt_name;
        if (!is_relevant_entity_class(n)) continue;
        write_entity_update(c, u, d, n);
    }
    for (size_t i = 0; i < m->data.explicit_deletes_count; i++)
    {
        begin_record(c, "entityDelete");
        fprintf(c->output, ",\"entity\":%d}", m->data.explicit_deletes[i]);
    }
}
/* Mark the demo stop message as observed. */
static void on_stop(parser_state *s, dg_stop *p)
{
    (void)p;
    ((extraction_context *)s->client_state)->stop_seen = 1;
}
/* Read a 32-bit little-endian integer without alignment assumptions. */
static uint32_t read_little_endian_u32(const unsigned char *p)
{
    return (uint32_t)p[0] | ((uint32_t)p[1] << 8) | ((uint32_t)p[2] << 16) | ((uint32_t)p[3] << 24);
}
/* Reject unsupported or malformed demo headers before parsing. */
static int validate_demo_header(const char *path)
{
    unsigned char h[1072];
    FILE *f = fopen(path, "rb");
    if (!f) return 0;
    int ok = fread(h, 1, sizeof h, f) == sizeof h;
    if (ok) ok = !memcmp(h, "HL2DEMO\0", 8) && read_little_endian_u32(h + 8) == 3 && read_little_endian_u32(h + 12) == 24;
    if (ok) for (int i = 16; i < 1056; i += 260) if (!memchr(h + i, 0, 260)) ok = 0;
    if (ok) ok = !strcmp((const char *)h + 796, "cstrike") && h[536] != 0;
    if (ok)
    {
        float duration;
        uint32_t raw = read_little_endian_u32(h + 1056);
        memcpy(&duration, &raw, 4);
        ok = isfinite(duration) && duration >= 0 && read_little_endian_u32(h + 1060) <= INT32_MAX && read_little_endian_u32(h + 1064) <= INT32_MAX && read_little_endian_u32(h + 1068) <= INT32_MAX;
    }
    if (ok) ok = fseek(f, 0, SEEK_END) == 0;
    long size = ok ? ftell(f) : -1;
    fclose(f);
    return ok && size >= 1072 && size <= 512L * 1024 * 1024;
}
/* Validate CLI arguments, run the parser and finalize output integrity diagnostics. */
int main(int argc, char **argv)
{
    if (argc == 2 && !strcmp(argv[1], "--version"))
    {
        puts("corleon-extractor 1.0.0");
        return 0;
    }
    if (argc != 4 || strcmp(argv[2], "--output") || !strcmp(argv[1], argv[3]))
    {
        fprintf(stderr, "usage: corleon-extractor input.dem --output match.json\n");
        return 2;
    }
    if (!validate_demo_header(argv[1]))
    {
        fprintf(stderr, "invalid or unsupported CS:S demo header\n");
        return 2;
    }
    extraction_context c = {0};
    c.first_record = 1;
    c.userinfo_table_id = -1;
    c.output = fopen(argv[3], "wbx");
    if (!c.output)
    {
        fprintf(stderr, "cannot create exclusive output\n");
        return 2;
    }
    fputs("{\"schemaVersion\":1,\"extractorVersion\":\"1.0.0\",\"records\":[", c.output);
    dg_settings settings;
    dg_settings_init(&settings);
    settings.client_state = &c;
    settings.header_handler = on_header;
    settings.packet_handler = on_packet;
    settings.packet_parsed_handler = on_parsed_packet;
    settings.packetentities_parsed_handler = on_entity_updates;
    settings.stop_handler = on_stop;
    dg_parse_result r = dg_parse_file(&settings, argv[1]);
    int partial = r.error || !c.header_seen || !c.stop_seen || c.property_error_count;
    fprintf(c.output,
            "\n],\"captureIntegrity\":\"%s\",\"diagnostics\":{\"packets\":%u,\"gameEvents\":%u,\"entityUpdates\":%u,"
            "\"propertyErrors\":%u,\"stopSeen\":%s,\"parserError\":",
            partial ? "Partial" : "Complete", c.packet_count, c.game_event_count, c.entity_update_count,
            c.property_error_count, c.stop_seen ? "true" : "false");
    if (r.error) write_json_string(c.output, r.error_message);
    else fputs("null", c.output);
    fputs("}}\n", c.output);
    int bad = ferror(c.output);
    if (fclose(c.output)) bad = 1;
    return bad || partial ? 1 : 0;
}