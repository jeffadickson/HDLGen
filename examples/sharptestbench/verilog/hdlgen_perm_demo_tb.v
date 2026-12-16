`timescale 1ns/1ps
module hdlgen_perm_demo_tb;
    reg clk=0, rst=1, in_valid=0; wire out_valid;
    reg [15:0] in_0=0; wire [15:0] out_0;
    reg [15:0] in_1=0; wire [15:0] out_1;
    reg [15:0] in_2=0; wire [15:0] out_2;
    reg [15:0] in_3=0; wire [15:0] out_3;
    reg [15:0] in_4=0; wire [15:0] out_4;
    reg [15:0] in_5=0; wire [15:0] out_5;
    reg [15:0] in_6=0; wire [15:0] out_6;
    reg [15:0] in_7=0; wire [15:0] out_7;
    always #5 clk = ~clk;
    hdlgen_perm_demo dut(.clk(clk),.rst(rst),.in_valid(in_valid),.out_valid(out_valid)
        ,.in_0(in_0),.out_0(out_0)
        ,.in_1(in_1),.out_1(out_1)
        ,.in_2(in_2),.out_2(out_2)
        ,.in_3(in_3),.out_3(out_3)
        ,.in_4(in_4),.out_4(out_4)
        ,.in_5(in_5),.out_5(out_5)
        ,.in_6(in_6),.out_6(out_6)
        ,.in_7(in_7),.out_7(out_7)
    );
    integer errors = 0;
    initial begin repeat(2) @(posedge clk); rst = 0; @(negedge clk); in_valid = 1;
        in_0 = 10;
        in_1 = 11;
        in_2 = 12;
        in_3 = 13;
        in_4 = 14;
        in_5 = 15;
        in_6 = 16;
        in_7 = 17;
        @(posedge clk); #1;
        if (out_0 !== 10) errors = errors + 1;
        if (out_2 !== 11) errors = errors + 1;
        if (out_4 !== 12) errors = errors + 1;
        if (out_6 !== 13) errors = errors + 1;
        if (out_1 !== 14) errors = errors + 1;
        if (out_3 !== 15) errors = errors + 1;
        if (out_5 !== 16) errors = errors + 1;
        if (out_7 !== 17) errors = errors + 1;
        if (errors == 0) $display("PASS: hdlgen_perm_demo"); else $fatal(1); $finish; end
endmodule
