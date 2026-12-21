// SHA-256, FIPS 180-4, for one ASCII message block (at most 55 bytes).
// Used only to turn the 24-character profile code into its stored verifier.
#if defined _game_link_hash_included
 #endinput
#endif
#define _game_link_hash_included

static const int GameLinkK[64] = {
    0x428a2f98,0x71374491,0xb5c0fbcf,0xe9b5dba5,0x3956c25b,0x59f111f1,0x923f82a4,0xab1c5ed5,
    0xd807aa98,0x12835b01,0x243185be,0x550c7dc3,0x72be5d74,0x80deb1fe,0x9bdc06a7,0xc19bf174,
    0xe49b69c1,0xefbe4786,0x0fc19dc6,0x240ca1cc,0x2de92c6f,0x4a7484aa,0x5cb0a9dc,0x76f988da,
    0x983e5152,0xa831c66d,0xb00327c8,0xbf597fc7,0xc6e00bf3,0xd5a79147,0x06ca6351,0x14292967,
    0x27b70a85,0x2e1b2138,0x4d2c6dfc,0x53380d13,0x650a7354,0x766a0abb,0x81c2c92e,0x92722c85,
    0xa2bfe8a1,0xa81a664b,0xc24b8b70,0xc76c51a3,0xd192e819,0xd6990624,0xf40e3585,0x106aa070,
    0x19a4c116,0x1e376c08,0x2748774c,0x34b0bcb5,0x391c0cb3,0x4ed8aa4a,0x5b9cca4f,0x682e6ff3,
    0x748f82ee,0x78a5636f,0x84c87814,0x8cc70208,0x90befffa,0xa4506ceb,0xbef9a3f7,0xc67178f2
};
static int GameLinkRotate(int value,int bits) { return (value>>>bits)|(value<<(32-bits)); }
bool GameLinkHash(const char[] input,char output[65]) {
    int length=strlen(input);
    if(length>55)return false;
    int words[64],digest[8];
    for(int i=0;i<length;i++)words[i/4]|=(input[i]&255)<<(24-8*(i%4));
    words[length/4]|=0x80<<(24-8*(length%4));words[15]=length*8;
    for(int i=16;i<64;i++) {
        int x=words[i-15],y=words[i-2];
        words[i]=words[i-16]+(GameLinkRotate(x,7)^GameLinkRotate(x,18)^(x>>>3))+words[i-7]+(GameLinkRotate(y,17)^GameLinkRotate(y,19)^(y>>>10));
    }
    digest[0]=0x6a09e667;digest[1]=0xbb67ae85;digest[2]=0x3c6ef372;digest[3]=0xa54ff53a;
    digest[4]=0x510e527f;digest[5]=0x9b05688c;digest[6]=0x1f83d9ab;digest[7]=0x5be0cd19;
    int a=digest[0],b=digest[1],c=digest[2],d=digest[3],e=digest[4],f=digest[5],g=digest[6],h=digest[7];
    for(int i=0;i<64;i++) {
        int first=h+(GameLinkRotate(e,6)^GameLinkRotate(e,11)^GameLinkRotate(e,25))+((e&f)^((~e)&g))+GameLinkK[i]+words[i];
        int second=(GameLinkRotate(a,2)^GameLinkRotate(a,13)^GameLinkRotate(a,22))+((a&b)^(a&c)^(b&c));
        h=g;g=f;f=e;e=d+first;d=c;c=b;b=a;a=first+second;
    }
    digest[0]+=a;digest[1]+=b;digest[2]+=c;digest[3]+=d;digest[4]+=e;digest[5]+=f;digest[6]+=g;digest[7]+=h;
    for(int i=0;i<8;i++)FormatEx(output[i*8],65-i*8,"%08x",digest[i]);
    return true;
}
