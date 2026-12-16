`timescale 1ns/1ps
module hdlgen_ntt8_demo_tb;
    reg clk=0, rst=1, start=0; wire done;
    reg [15:0] in_0=0; wire [15:0] out_0;
    reg [15:0] in_1=0; wire [15:0] out_1;
    reg [15:0] in_2=0; wire [15:0] out_2;
    reg [15:0] in_3=0; wire [15:0] out_3;
    reg [15:0] in_4=0; wire [15:0] out_4;
    reg [15:0] in_5=0; wire [15:0] out_5;
    reg [15:0] in_6=0; wire [15:0] out_6;
    reg [15:0] in_7=0; wire [15:0] out_7;
    always #5 clk = ~clk;
    hdlgen_ntt8_demo dut(.clk(clk),.rst(rst),.start(start),.done(done)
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
    initial begin repeat(2) @(posedge clk); rst = 0; @(negedge clk); start = 1;
        in_0 = 1;
        in_1 = 2;
        in_2 = 3;
        in_3 = 4;
        in_4 = 5;
        in_5 = 6;
        in_6 = 7;
        in_7 = 8;
        @(posedge clk); @(negedge clk); start = 0; repeat(3) @(posedge clk); #1;
        if (!done) errors = errors + 1;
        if (out_0 !== 36) errors = errors + 1;
        if (out_1 !== 174) errors = errors + 1;
        if (out_2 !== 189) errors = errors + 1;
        if (out_3 !== 45) errors = errors + 1;
        if (out_4 !== 253) errors = errors + 1;
        if (out_5 !== 204) errors = errors + 1;
        if (out_6 !== 60) errors = errors + 1;
        if (out_7 !== 75) errors = errors + 1;
        if (errors == 0) $display("PASS: hdlgen_ntt8_demo"); else $fatal(1); $finish; end
endmodule
