`timescale 1ns/1ps
module hdlgen_median8_demo_tb;
    reg clk=0, rst=1, in_valid=0; wire out_valid; wire signed [15:0] median_out;
    reg signed [15:0] in_0=0;
    reg signed [15:0] in_1=0;
    reg signed [15:0] in_2=0;
    reg signed [15:0] in_3=0;
    reg signed [15:0] in_4=0;
    reg signed [15:0] in_5=0;
    reg signed [15:0] in_6=0;
    reg signed [15:0] in_7=0;
    always #5 clk = ~clk;
    hdlgen_median8_demo dut(.clk(clk),.rst(rst),.in_valid(in_valid),.out_valid(out_valid),.median_out(median_out)
        ,.in_0(in_0)
        ,.in_1(in_1)
        ,.in_2(in_2)
        ,.in_3(in_3)
        ,.in_4(in_4)
        ,.in_5(in_5)
        ,.in_6(in_6)
        ,.in_7(in_7)
    );
    initial begin repeat(2) @(posedge clk); rst = 0; @(negedge clk); in_valid = 1;
        in_0 = 3;
        in_1 = 10;
        in_2 = 17;
        in_3 = 24;
        in_4 = 2;
        in_5 = 9;
        in_6 = 16;
        in_7 = 23;
        @(posedge clk); #1; if (!out_valid || median_out !== 16) $fatal(1);
        $display("PASS: hdlgen_median8_demo"); $finish; end
endmodule
