`timescale 1ns/1ps
module hdlgen_cic_demo (input wire clk, input wire rst, input wire in_valid,
    input wire signed [15:0] x, output reg out_valid, output reg signed [21:0] y);
    reg signed [21:0] integ_0; reg signed [21:0] comb_d_0;
    reg signed [21:0] integ_n_0; reg signed [21:0] comb_v_0;
    reg signed [21:0] integ_1; reg signed [21:0] comb_d_1;
    reg signed [21:0] integ_n_1; reg signed [21:0] comb_v_1;
    reg signed [21:0] integ_2; reg signed [21:0] comb_d_2;
    reg signed [21:0] integ_n_2; reg signed [21:0] comb_v_2;
    reg [7:0] dec_cnt;
    always @(posedge clk) begin
        if (rst) begin out_valid <= 0; y <= 0; dec_cnt <= 0;
            integ_0 <= 0; comb_d_0 <= 0;
            integ_1 <= 0; comb_d_1 <= 0;
            integ_2 <= 0; comb_d_2 <= 0;
        end else begin out_valid <= 0;
            if (in_valid) begin
                integ_n_0 = integ_0 + {{6{x[15]}}, x};
                integ_n_1 = integ_1 + integ_n_0;
                integ_n_2 = integ_2 + integ_n_1;
                integ_0 <= integ_n_0;
                integ_1 <= integ_n_1;
                integ_2 <= integ_n_2;
                if (dec_cnt == 8'd3) begin
                    dec_cnt <= 0;
                    comb_v_0 = integ_n_2 - comb_d_0; comb_d_0 <= integ_n_2;
                    comb_v_1 = comb_v_0 - comb_d_1; comb_d_1 <= comb_v_0;
                    comb_v_2 = comb_v_1 - comb_d_2; comb_d_2 <= comb_v_1;
                    y <= comb_v_2; out_valid <= 1'b1;
                end else dec_cnt <= dec_cnt + 1;
            end
        end
    end
endmodule
