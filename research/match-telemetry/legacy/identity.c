#include "demogobbler.h"
#include <stdio.h>
#include <string.h>
static int table=-1,next=0;
static void dump(int tick,dg_sentry *s){for(unsigned i=0;i<s->values_length;i++){dg_sentry_value*v=s->values+i;printf("%d\t%u\t%d\t",tick,v->entry_index,v->has_user_data);if(v->has_user_data){dg_bitstream b=v->userdata;while(dg_bitstream_bits_left(&b)>=8)printf("%02x",(unsigned)dg_bitstream_read_uint(&b,8));}puts("");}}
static void packet(parser_state*s,packet_parsed*p){(void)s;for(unsigned i=0;i<p->message_count;i++){packet_net_message*m=p->messages+i;if(m->mtype==svc_create_stringtable){if(!strcmp(m->message_svc_create_stringtable.name,"userinfo")){table=next;dump(p->orig.preamble.tick,&m->message_svc_create_stringtable.stringtable);}next++;}else if(m->mtype==svc_update_stringtable&&m->message_svc_update_stringtable.table_id==table)dump(p->orig.preamble.tick,&m->message_svc_update_stringtable.parsed_sentry);}}
int main(int argc,char**argv){if(argc!=2)return 2;dg_settings s;dg_settings_init(&s);s.packet_parsed_handler=packet;dg_parse_result r=dg_parse_file(&s,argv[1]);if(r.error){fprintf(stderr,"%s\n",r.error_message);return 1;}return 0;}
