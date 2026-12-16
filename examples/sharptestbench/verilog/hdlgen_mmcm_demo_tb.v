`timescale 1ns/1ps
module hdlgen_mmcm_demo_tb;
    reg clk=0, rst=1, in_valid=0; reg [1:0] sel=0; reg signed [15:0] x=0;
    wire out_valid; wire signed [22:0] y;
    always #5 clk = ~clk;
    hdlgen_mmcm_demo dut(.clk(clk),.rst(rst),.in_valid(in_valid),.sel(sel),.x(x),.out_valid(out_valid),.y(y));
    integer errors = 0;
    initial begin repeat(2) @(posedge clk); rst = 0;
        @(negedge clk); in_valid=1; sel=0; x=13; @(posedge clk); #1;
        if (!out_valid || $signed(y) !== (13 * 5)) errors = errors + 1;
        @(negedge clk); in_valid=1; sel=1; x=13; @(posedge clk); #1;
        if (!out_valid || $signed(y) !== (13 * 13)) errors = errors + 1;
        @(negedge clk); in_valid=1; sel=2; x=13; @(posedge clk); #1;
        if (!out_valid || $signed(y) !== (13 * 29)) errors = errors + 1;
        @(negedge clk); in_valid=1; sel=3; x=13; @(posedge clk); #1;
        if (!out_valid || $signed(y) !== (13 * -45)) errors = errors + 1;
        if (errors == 0) $display("PASS: hdlgen_mmcm_demo"); else $fatal(1); $finish; end
endmodule
