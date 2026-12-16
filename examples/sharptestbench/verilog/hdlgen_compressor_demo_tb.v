`timescale 1ns/1ps
module hdlgen_compressor_demo_tb;
    reg clk=0, rst=1, in_valid=0; wire out_valid;
    reg signed [15:0] in_0=0;
    reg signed [15:0] in_1=0;
    reg signed [15:0] in_2=0;
    reg signed [15:0] in_3=0;
    reg signed [15:0] in_4=0;
    reg signed [15:0] in_5=0;
    reg signed [15:0] in_6=0;
    wire signed [19:0] sum_out;
    always #5 clk = ~clk;
    hdlgen_compressor_demo dut(.clk(clk),.rst(rst),.in_valid(in_valid),.out_valid(out_valid),.sum_out(sum_out)
        ,.in_0(in_0)
        ,.in_1(in_1)
        ,.in_2(in_2)
        ,.in_3(in_3)
        ,.in_4(in_4)
        ,.in_5(in_5)
        ,.in_6(in_6)
    );
    initial begin repeat(2) @(posedge clk); rst = 0; @(negedge clk); in_valid = 1;
        in_0 = 5;
        in_1 = -3;
        in_2 = 7;
        in_3 = -5;
        in_4 = 9;
        in_5 = -7;
        in_6 = 11;
        @(posedge clk); #1; if (!out_valid || $signed(sum_out) !== 17) $fatal(1);
        $display("PASS: hdlgen_compressor_demo"); $finish; end
endmodule
