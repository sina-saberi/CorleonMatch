#include "demogobbler.h"
#include "demogobbler/conversions.h"
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <math.h>
#include <stdint.h>
typedef struct
{
    FILE *f;
    int first, tick, stopped, header;
    unsigned packets, events, updates, errors;
    int userinfo_table, next_table;
} ctx;
static void str(FILE *f, const char *s)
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
            else if (c < 32 || c >= 127)
                fprintf(f, "\\u%04x", c);
            else
                fputc(c, f);
        }
    fputc('"', f);
}
static void num(FILE *f, double x)
{
    if (isfinite(x))
        fprintf(f, "%.9g", x);
    else
        fputs("null", f);
}
static void row(ctx *c, const char *k)
{
    if (!c->first)
        fputc(',', c->f);
    c->first = 0;
    fputs("\n{\"kind\":", c->f);
    str(c->f, k);
    fprintf(c->f, ",\"tick\":%d", c->tick);
}
static void bits(FILE *f, dg_bitstream b)
{
    fprintf(f, "\"bitLength\":%lld,\"hex\":\"", (long long)dg_bitstream_bits_left(&b));
    while (dg_bitstream_bits_left(&b) > 0)
    {
        int n = dg_bitstream_bits_left(&b) > 8 ? 8 : (int)dg_bitstream_bits_left(&b);
        fprintf(f, "%02x", (unsigned)dg_bitstream_read_uint(&b, n));
    }
    fputc('"', f);
}
static void val(FILE *f, dg_sendprop *p, dg_prop_value_inner v)
{
    switch (p->proptype)
    {
    case sendproptype_int:
        if (p->flag_unsigned)
            fprintf(f, "%u", v.unsigned_val);
        else
            fprintf(f, "%d", v.signed_val);
        break;
    case sendproptype_float:
        num(f, dg_prop_to_float(p, v));
        break;
    case sendproptype_string:
        str(f, v.str_val ? v.str_val->str : NULL);
        break;
    case sendproptype_vector2:
        fputc('[', f);
        num(f, dg_prop_to_float(p, v.v2_val->x));
        fputc(',', f);
        num(f, dg_prop_to_float(p, v.v2_val->y));
        fputc(']', f);
        break;
    case sendproptype_vector3:
        fputc('[', f);
        num(f, dg_prop_to_float(p, v.v3_val->x));
        fputc(',', f);
        num(f, dg_prop_to_float(p, v.v3_val->y));
        fputc(',', f);
        if (p->flag_normal)
            fprintf(f, "%d", v.v3_val->_sign);
        else
            num(f, dg_prop_to_float(p, v.v3_val->z));
        fputc(']', f);
        break;
    case sendproptype_array:
        fputc('[', f);
        for (size_t i = 0; i < v.arr_val->array_size; i++)
        {
            if (i)
                fputc(',', f);
            val(f, p->array_prop, v.arr_val->values[i]);
        }
        fputc(']', f);
        break;
    default:
        fputs("null", f);
    }
}
static void header(parser_state *s, dg_header *h)
{
    ctx *c = s->client_state;
    c->header = 1;
    row(c, "header");
    fprintf(c->f,
            ",\"demoProtocol\":%d,\"networkProtocol\":%d,\"ticks\":%d,\"frames\":%d,\"duration\":", h->demo_protocol,
            h->net_protocol, h->tick_count, h->frame_count);
    num(c->f, h->seconds);
    fputs(",\"map\":", c->f);
    str(c->f, h->map_name);
    fputs(",\"game\":", c->f);
    str(c->f, h->game_directory);
    fputs(",\"server\":", c->f);
    str(c->f, h->server_name);
    fputs(",\"client\":", c->f);
    str(c->f, h->client_name);
    fputc('}', c->f);
}
static void packet(parser_state *s, dg_packet *p)
{
    ctx *c = s->client_state;
    c->tick = p->preamble.tick;
    c->packets++;
}
static void identity(ctx *c, dg_sentry *s)
{
    for (unsigned i = 0; i < s->values_length; i++)
    {
        dg_sentry_value *v = s->values + i;
        row(c, "identitySnapshot");
        fprintf(c->f, ",\"slot\":%u,\"hasUserData\":%s", v->entry_index, v->has_user_data ? "true" : "false");
        if (v->has_user_data)
        {
            fputc(',', c->f);
            bits(c->f, v->userdata);
        }
        fputc('}', c->f);
    }
}
static void parsed(parser_state *s, packet_parsed *p)
{
    ctx *c = s->client_state;
    c->tick = p->orig.preamble.tick;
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
            c->events++;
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
                c->userinfo_table = c->next_table;
                identity(c, &m->message_svc_create_stringtable.stringtable);
            }
            c->next_table++;
            k = "createStringTable";
            b = m->message_svc_create_stringtable.data;
            break;
        case svc_update_stringtable:
            if (c->userinfo_table >= 0 && m->message_svc_update_stringtable.table_id == (unsigned)c->userinfo_table)
                identity(c, &m->message_svc_update_stringtable.parsed_sentry);
            k = "updateStringTable";
            b = m->message_svc_update_stringtable.data;
            break;
        case net_setconvar:
            row(c, "serverConfiguration");
            fputs(",\"values\":[", c->f);
            for (unsigned j = 0; j < m->message_net_setconvar.count; j++)
            {
                if (j)
                    fputc(',', c->f);
                fputs("{\"name\":", c->f);
                str(c->f, m->message_net_setconvar.convars[j].name);
                fputs(",\"value\":", c->f);
                str(c->f, m->message_net_setconvar.convars[j].value);
                fputc('}', c->f);
            }
            fputs("]}", c->f);
            break;
        default:
            break;
        }
        if (k)
        {
            row(c, k);
            fprintf(c->f, ",\"messageIndex\":%u,", i);
            if (m->mtype == svc_create_stringtable)
            {
                fputs("\"name\":", c->f);
                str(c->f, m->message_svc_create_stringtable.name);
                fputc(',', c->f);
            }
            if (m->mtype == svc_update_stringtable)
                fprintf(c->f, "\"tableId\":%u,", m->message_svc_update_stringtable.table_id);
            if (m->mtype == svc_user_message)
                fprintf(c->f, "\"messageType\":%u,", m->message_svc_user_message.msg_type);
            if (m->mtype == svc_game_event_list)
                fprintf(c->f, "\"eventCount\":%u,", m->message_svc_game_event_list.events);
            bits(c->f, b);
            fputc('}', c->f);
        }
    }
}
static void entities(parser_state *s, dg_svc_packetentities_parsed *m)
{
    ctx *c = s->client_state;
    for (size_t i = 0; i < m->data.ent_updates_count; i++)
    {
        dg_ent_update *u = m->data.ent_updates + i;
        if (u->datatable_id < 0 || (unsigned)u->datatable_id >= s->entity_state.serverclass_count)
        {
            c->errors++;
            continue;
        }
        dg_serverclass_data *d = s->entity_state.class_datas + u->datatable_id;
        const char *n = d->dt_name;
        if (!n || !(strstr(n, "Player") || strstr(n, "Weapon") || strstr(n, "Grenade") || strstr(n, "Flashbang") ||
                    strstr(n, "C4") || strstr(n, "Team") || strstr(n, "GameRules") || strstr(n, "Ragdoll")))
            continue;
        row(c, "entityUpdate");
        c->updates++;
        fprintf(c->f, ",\"entity\":%d,\"updateType\":%zu,\"classId\":%d,\"handle\":%d,\"class\":", u->ent_index,
                u->update_type, u->datatable_id, u->handle);
        str(c->f, n);
        fputs(",\"properties\":[", c->f);
        int first = 1;
        for (size_t j = 0; j < u->prop_value_array_size; j++)
        {
            prop_value *v = u->prop_value_array + j;
            if (v->prop_index >= d->prop_count)
            {
                c->errors++;
                continue;
            }
            dg_sendprop *p = d->props + v->prop_index;
            if (!first)
                fputc(',', c->f);
            first = 0;
            fprintf(c->f, "{\"index\":%u,\"name\":", v->prop_index);
            char name[1024];
            if (p->baseclass && p->proptype != sendproptype_datatable)
                snprintf(name, sizeof name, "%s.%s", p->baseclass->name, p->name);
            else
                snprintf(name, sizeof name, "%s", p->name);
            str(c->f, name);
            fputs(",\"value\":", c->f);
            val(c->f, p, v->value);
            fputc('}', c->f);
        }
        fputs("]}", c->f);
    }
    for (size_t i = 0; i < m->data.explicit_deletes_count; i++)
    {
        row(c, "entityDelete");
        fprintf(c->f, ",\"entity\":%d}", m->data.explicit_deletes[i]);
    }
}
static void stop(parser_state *s, dg_stop *p)
{
    (void)p;
    ((ctx *)s->client_state)->stopped = 1;
}
static uint32_t le32(const unsigned char *p)
{
    return (uint32_t)p[0] | ((uint32_t)p[1] << 8) | ((uint32_t)p[2] << 16) | ((uint32_t)p[3] << 24);
}
static int preflight(const char *path)
{
    unsigned char h[1072];
    FILE *f = fopen(path, "rb");
    if (!f)
        return 0;
    int ok = fread(h, 1, sizeof h, f) == sizeof h;
    if (ok)
        ok = !memcmp(h, "HL2DEMO\0", 8) && le32(h + 8) == 3 && le32(h + 12) == 24;
    if (ok)
        for (int i = 16; i < 1056; i += 260)
            if (!memchr(h + i, 0, 260))
                ok = 0;
    if (ok)
        ok = !strcmp((const char *)h + 796, "cstrike") && h[536] != 0;
    if (ok)
    {
        float duration;
        uint32_t raw = le32(h + 1056);
        memcpy(&duration, &raw, 4);
        ok = isfinite(duration) && duration >= 0 && le32(h + 1060) <= INT32_MAX && le32(h + 1064) <= INT32_MAX &&
             le32(h + 1068) <= INT32_MAX;
    }
    if (ok)
        ok = fseek(f, 0, SEEK_END) == 0;
    long size = ok ? ftell(f) : -1;
    fclose(f);
    return ok && size >= 1072 && size <= 512L * 1024 * 1024;
}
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
    if (!preflight(argv[1]))
    {
        fprintf(stderr, "invalid or unsupported CS:S demo header\n");
        return 2;
    }
    ctx c = {0};
    c.first = 1;
    c.userinfo_table = -1;
    c.f = fopen(argv[3], "wbx");
    if (!c.f)
    {
        fprintf(stderr, "cannot create exclusive output\n");
        return 2;
    }
    fputs("{\"schemaVersion\":1,\"extractorVersion\":\"1.0.0\",\"records\":[", c.f);
    dg_settings settings;
    dg_settings_init(&settings);
    settings.client_state = &c;
    settings.header_handler = header;
    settings.packet_handler = packet;
    settings.packet_parsed_handler = parsed;
    settings.packetentities_parsed_handler = entities;
    settings.stop_handler = stop;
    dg_parse_result r = dg_parse_file(&settings, argv[1]);
    int partial = r.error || !c.header || !c.stopped || c.errors;
    fprintf(c.f,
            "\n],\"captureIntegrity\":\"%s\",\"diagnostics\":{\"packets\":%u,\"gameEvents\":%u,\"entityUpdates\":%u,"
            "\"propertyErrors\":%u,\"stopSeen\":%s,\"parserError\":",
            partial ? "Partial" : "Complete", c.packets, c.events, c.updates, c.errors, c.stopped ? "true" : "false");
    if (r.error)
        str(c.f, r.error_message);
    else
        fputs("null", c.f);
    fputs("}}\n", c.f);
    int bad = ferror(c.f);
    if (fclose(c.f))
        bad = 1;
    return bad || partial ? 1 : 0;
}